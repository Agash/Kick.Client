using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Kick.Client.Serialization;

namespace Kick.Client.Authentication;

/// <summary>
/// Signs in with Kick and keeps one token, a user's or the app's own, renewed for the API client. An app that acts for
/// several users has one client for each.
/// </summary>
public sealed class KickOAuthClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly KickOAuthOptions _options;
    private readonly Uri _tokenEndpoint;
    private readonly Uri _revocationEndpoint;
    private readonly Uri _introspectionEndpoint;
    private readonly TimeProvider _timeProvider;
    private readonly Func<KickToken, CancellationToken, Task>? _tokenRefreshed;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private Session? _session;

    /// <summary>
    /// Initializes a new instance of the <see cref="KickOAuthClient"/> class.
    /// </summary>
    /// <param name="http">Sends the token requests. The caller owns it.</param>
    /// <param name="options">OAuth configuration (client ID, redirect URI, scopes).</param>
    /// <param name="oAuthBaseUrl">The identity server's address; null is Kick's.</param>
    /// <param name="timeProvider">The clock token lifetimes are measured with. Defaults to the system clock.</param>
    /// <param name="tokenRefreshed">
    /// Stores a refreshed user token. Kick issues a new refresh token each time, so without this the stored one stops
    /// working. When it fails, the call that refreshed the token throws, and the client goes on with the new token.
    /// </param>
    public KickOAuthClient(
        HttpClient http,
        KickOAuthOptions options,
        Uri? oAuthBaseUrl = null,
        TimeProvider? timeProvider = null,
        Func<KickToken, CancellationToken, Task>? tokenRefreshed = null
    )
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        _http = http;
        _options = options;
        Uri server = oAuthBaseUrl ?? KickClientOptions.DefaultOAuthBaseUrl;
        _tokenEndpoint = new Uri(server, "/oauth/token");
        _revocationEndpoint = new Uri(server, "/oauth/revoke");
        _introspectionEndpoint = new Uri(server, "/oauth/token/introspect");
        _timeProvider = timeProvider ?? TimeProvider.System;
        _tokenRefreshed = tokenRefreshed;
    }

    /// <summary>
    /// Returns the current access token. One that is about to expire is replaced first: a user's through its refresh
    /// token, the app's own by asking for another.
    /// </summary>
    /// <param name="ct">Cancels the request.</param>
    /// <returns>The access token.</returns>
    /// <exception cref="InvalidOperationException">Nobody is signed in, or the token expired and cannot be renewed.</exception>
    /// <exception cref="HttpRequestException">Kick did not renew the token.</exception>
    public async ValueTask<string> GetAccessTokenAsync(CancellationToken ct = default)
    {
        if (UsableToken() is { } usable)
        {
            return usable;
        }

        // One refresh at a time: Kick replaces the refresh token, so a second request with the old one fails.
        await _refreshGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (UsableToken() is { } refreshed)
            {
                return refreshed;
            }

            Session session = Volatile.Read(ref _session) ?? throw NotSignedIn();
            KickToken token = await RenewAsync(session, ct).ConfigureAwait(false);
            Session? found = Interlocked.CompareExchange(
                ref _session,
                session with
                {
                    Token = token,
                },
                session
            );
            if (!ReferenceEquals(found, session))
            {
                // Someone signed in or out during the request; the renewed token belongs to the sign-in before.
                return UsableToken() ?? throw NotSignedIn();
            }

            if (!session.IsApp && _tokenRefreshed is not null)
            {
                await _tokenRefreshed(token, ct).ConfigureAwait(false);
            }

            return token.AccessToken;
        }
        finally
        {
            _ = _refreshGate.Release();
        }
    }

    /// <summary>
    /// Seeds the client with a previously-obtained token (e.g., restored from persisted storage).
    /// After calling this method, <see cref="GetAccessTokenAsync"/> will return or auto-refresh the token.
    /// </summary>
    /// <param name="token">The user's token.</param>
    public void SetToken(KickToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        Volatile.Write(ref _session, new Session(token, IsApp: false));
    }

    /// <summary>Exchanges the code of a sign-in for the user's token, which becomes the client's.</summary>
    /// <param name="code">The code Kick returned to the redirect address.</param>
    /// <param name="codeVerifier">The sign-in's <see cref="KickAuthorization.CodeVerifier"/>.</param>
    /// <param name="ct">Cancels the request.</param>
    /// <returns>The token, to store it.</returns>
    /// <exception cref="HttpRequestException">Kick refused the code.</exception>
    public async Task<KickToken> ExchangeCodeAsync(
        string code,
        string codeVerifier,
        CancellationToken ct = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(codeVerifier);

        Dictionary<string, string> form = new(StringComparer.Ordinal)
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["client_id"] = _options.ClientId,
            ["redirect_uri"] = _options.RedirectUri.OriginalString,
            ["code_verifier"] = codeVerifier,
        };
        if (_options.ClientSecret is not null)
        {
            form["client_secret"] = _options.ClientSecret;
        }

        KickToken token = await PostTokenFormAsync(form, ct).ConfigureAwait(false);
        SetToken(token);
        return token;
    }

    /// <summary>
    /// Signs the app itself in, for requests without a user. Its token becomes the client's and replaces a user's.
    /// </summary>
    /// <param name="ct">Cancels the request.</param>
    /// <returns>The app's token.</returns>
    /// <exception cref="InvalidOperationException">No client secret is configured; Kick requires one here.</exception>
    /// <exception cref="HttpRequestException">Kick refused the app.</exception>
    public async Task<KickToken> GetAppTokenAsync(CancellationToken ct = default)
    {
        KickToken token = await RequestAppTokenAsync(ct).ConfigureAwait(false);
        Volatile.Write(ref _session, new Session(token, IsApp: true));
        return token;
    }

    /// <summary>
    /// Revokes an access token or a refresh token (RFC 7009). Kick revokes the other token of the same grant with it
    /// and also reports success for a token that does not exist.
    /// </summary>
    /// <param name="token">The access or refresh token to revoke.</param>
    /// <param name="ct">Cancels the request.</param>
    /// <exception cref="InvalidOperationException">No client secret is configured; Kick requires one here.</exception>
    /// <exception cref="HttpRequestException">Kick did not revoke the token.</exception>
    public async Task RevokeTokenAsync(string token, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        if (_options.ClientSecret is null)
        {
            throw new InvalidOperationException("ClientSecret is required to revoke a token.");
        }

        // RFC 6749 section 2.3.1: the id and the secret are form-encoded before they are joined.
        string credentials =
            $"{Uri.EscapeDataString(_options.ClientId)}:{Uri.EscapeDataString(_options.ClientSecret)}";
        using HttpRequestMessage request = new(HttpMethod.Post, _revocationEndpoint)
        {
            Content = new FormUrlEncodedContent([new("token", token)]),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials))
        );

        using HttpResponseMessage response = await _http
            .SendAsync(request, ct)
            .ConfigureAwait(false);
        _ = response.EnsureSuccessStatusCode();

        Session? session = Volatile.Read(ref _session);
        if (token == session?.Token.AccessToken || token == session?.Token.RefreshToken)
        {
            _ = Interlocked.CompareExchange(ref _session, value: null, session);
        }
    }

    /// <summary>Asks Kick what an access token is: whether it is valid, whose it is and what it may do.</summary>
    /// <param name="accessToken">The access token.</param>
    /// <param name="ct">Cancels the request.</param>
    /// <returns>What Kick knows about it. For an invalid token only <see cref="KickTokenInfo.IsActive"/> says something.</returns>
    /// <exception cref="HttpRequestException">Kick did not answer the question.</exception>
    public async Task<KickTokenInfo> IntrospectAsync(
        string accessToken,
        CancellationToken ct = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        using HttpRequestMessage request = new(HttpMethod.Post, _introspectionEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using HttpResponseMessage response = await _http
            .SendAsync(request, ct)
            .ConfigureAwait(false);
        _ = response.EnsureSuccessStatusCode();
        KickTokenInfoResponse? answer = await response
            .Content.ReadFromJsonAsync(KickJsonContext.Default.KickTokenInfoResponse, ct)
            .ConfigureAwait(false);
        return answer?.Data?.ToInfo()
            ?? throw new JsonException("Kick answered without token information.");
    }

    /// <inheritdoc/>
    public void Dispose() => _refreshGate.Dispose();

    private static InvalidOperationException NotSignedIn() =>
        new(
            "No valid token available. Call ExchangeCodeAsync, GetAppTokenAsync or SetToken first."
        );

    private Task<KickToken> RenewAsync(Session session, CancellationToken ct) =>
        session switch
        {
            { IsApp: true } => RequestAppTokenAsync(ct),
            { Token.RefreshToken: { } refreshToken } => RefreshTokenAsync(refreshToken, ct),
            _ => throw NotSignedIn(),
        };

    private string? UsableToken() =>
        Volatile.Read(ref _session)?.Token is { } token
        && token.ExpiresAt > _timeProvider.GetUtcNow().AddMinutes(2)
            ? token.AccessToken
            : null;

    private Task<KickToken> RequestAppTokenAsync(CancellationToken ct)
    {
        if (_options.ClientSecret is null)
        {
            throw new InvalidOperationException(
                "ClientSecret is required for client_credentials grant."
            );
        }

        Dictionary<string, string> form = new(StringComparer.Ordinal)
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
        };

        return PostTokenFormAsync(form, ct);
    }

    private async Task<KickToken> RefreshTokenAsync(string refreshToken, CancellationToken ct)
    {
        Dictionary<string, string> form = new(StringComparer.Ordinal)
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = _options.ClientId,
        };
        if (_options.ClientSecret is not null)
        {
            form["client_secret"] = _options.ClientSecret;
        }

        KickToken token = await PostTokenFormAsync(form, ct).ConfigureAwait(false);

        // RFC 6749 section 6: without a new refresh token the one that was sent stays valid.
        return token.RefreshToken is null ? token with { RefreshToken = refreshToken } : token;
    }

    private async Task<KickToken> PostTokenFormAsync(
        Dictionary<string, string> form,
        CancellationToken ct
    )
    {
        using FormUrlEncodedContent content = new(form);
        using HttpResponseMessage response = await _http
            .PostAsync(_tokenEndpoint, content, ct)
            .ConfigureAwait(false);
        _ = response.EnsureSuccessStatusCode();

        KickTokenAnswer answer = await response
            .Content.ReadFromJsonAsync(KickJsonContext.Default.KickTokenAnswer, ct)
            .ConfigureAwait(false)
            ?? throw new JsonException("Kick answered the token request with null.");
        return answer.ToToken(_timeProvider.GetUtcNow());
    }

    private sealed record Session(KickToken Token, bool IsApp);
}
