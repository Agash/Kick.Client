using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Kick.Client.Serialization;

namespace Kick.Client.Authentication;

/// <summary>
/// Handles OAuth 2.1 token exchanges against <c>https://id.kick.com</c>.
/// </summary>
public sealed class KickOAuthClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly KickOAuthOptions _options;
    private readonly Uri _tokenEndpoint;
    private readonly Uri _revocationEndpoint;
    private readonly Uri _introspectionEndpoint;
    private readonly TimeProvider _timeProvider;
    private readonly Func<KickTokenResponse, CancellationToken, Task>? _tokenRefreshed;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private KickTokenResponse? _currentToken;
    private bool _isAppToken;

    /// <summary>
    /// Initializes a new instance of the <see cref="KickOAuthClient"/> class.
    /// </summary>
    /// <param name="http">Sends the token requests. The caller owns it.</param>
    /// <param name="options">OAuth configuration (client ID, redirect URI, scopes).</param>
    /// <param name="oAuthBaseUrl">The identity server's address; null is Kick's.</param>
    /// <param name="timeProvider">The clock token lifetimes are measured with. Defaults to the system clock.</param>
    /// <param name="tokenRefreshed">
    /// Stores a refreshed token before it is used. Kick issues a new refresh token each time, so without this the
    /// stored one stops working.
    /// </param>
    public KickOAuthClient(
        HttpClient http,
        KickOAuthOptions options,
        Uri? oAuthBaseUrl = null,
        TimeProvider? timeProvider = null,
        Func<KickTokenResponse, CancellationToken, Task>? tokenRefreshed = null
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

            if (_isAppToken)
            {
                return (await GetAppTokenAsync(ct).ConfigureAwait(false)).AccessToken;
            }

            if (_currentToken?.RefreshToken is not { } refreshToken)
            {
                throw new InvalidOperationException(
                    "No valid token available. Call ExchangeCodeAsync, GetAppTokenAsync or SetToken first."
                );
            }

            KickTokenResponse token = await RefreshTokenAsync(refreshToken, ct)
                .ConfigureAwait(false);
            _currentToken = token;
            if (_tokenRefreshed is not null)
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
    public void SetToken(KickTokenResponse token)
    {
        ArgumentNullException.ThrowIfNull(token);
        _currentToken = token;
        _isAppToken = false;
    }

    /// <summary>Exchanges an authorization code (PKCE) for an access + refresh token pair.</summary>
    public async Task<KickTokenResponse> ExchangeCodeAsync(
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

        _currentToken = await PostTokenFormAsync(form, ct).ConfigureAwait(false);
        _isAppToken = false;
        return _currentToken;
    }

    /// <summary>Obtains an app access token via client_credentials grant.</summary>
    public async Task<KickTokenResponse> GetAppTokenAsync(CancellationToken ct = default)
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

        _currentToken = await PostTokenFormAsync(form, ct).ConfigureAwait(false);
        _isAppToken = true;
        return _currentToken;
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

        if (token == _currentToken?.AccessToken || token == _currentToken?.RefreshToken)
        {
            _currentToken = null;
            _isAppToken = false;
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
        return answer?.Data ?? throw new JsonException("Kick answered without token information.");
    }

    /// <inheritdoc/>
    public void Dispose() => _refreshGate.Dispose();

    private string? UsableToken() =>
        _currentToken is { } token && token.ExpiresAtUtc > _timeProvider.GetUtcNow().AddMinutes(2)
            ? token.AccessToken
            : null;

    private async Task<KickTokenResponse> RefreshTokenAsync(
        string refreshToken,
        CancellationToken ct
    )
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

        return await PostTokenFormAsync(form, ct).ConfigureAwait(false);
    }

    private async Task<KickTokenResponse> PostTokenFormAsync(
        Dictionary<string, string> form,
        CancellationToken ct
    )
    {
        using FormUrlEncodedContent content = new(form);
        using HttpResponseMessage response = await _http
            .PostAsync(_tokenEndpoint, content, ct)
            .ConfigureAwait(false);
        _ = response.EnsureSuccessStatusCode();

        KickTokenResponse token = await response
            .Content.ReadFromJsonAsync(KickJsonContext.Default.KickTokenResponse, ct)
            .ConfigureAwait(false)
            ?? throw new JsonException("Kick answered the token request with null.");
        DateTimeOffset now = _timeProvider.GetUtcNow();
        token.ExpiresAtUtc = now.AddSeconds(token.ExpiresInSeconds);
        token.RefreshExpiresAtUtc = token.RefreshExpiresInSeconds is int seconds
            ? now.AddSeconds(seconds)
            : null;
        return token;
    }
}
