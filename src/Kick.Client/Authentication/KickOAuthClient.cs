using System.Net.Http.Headers;
using System.Text;
using Kick.Client.Serialization;

namespace Kick.Client.Authentication;

/// <summary>
/// Handles OAuth 2.1 token exchanges against <c>https://id.kick.com</c>.
/// </summary>
public sealed class KickOAuthClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly KickOAuthOptions _options;
    private readonly string _oAuthBaseUrl;
    private readonly TimeProvider _timeProvider;
    private readonly Func<KickTokenResponse, CancellationToken, Task>? _tokenRefreshed;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private KickTokenResponse? _currentToken;

    /// <summary>
    /// Initializes a new <see cref="KickOAuthClient"/>.
    /// </summary>
    /// <param name="http">The <see cref="HttpClient"/> to use for token requests.</param>
    /// <param name="options">OAuth configuration (client ID, redirect URI, scopes).</param>
    /// <param name="oAuthBaseUrl">Base URL of the Kick identity server. Defaults to <c>https://id.kick.com</c>.</param>
    /// <param name="timeProvider">The clock token lifetimes are measured with. Defaults to the system clock.</param>
    /// <param name="tokenRefreshed">
    /// Stores a refreshed token before it is used. Kick issues a new refresh token each time, so without this the
    /// stored one stops working.
    /// </param>
    public KickOAuthClient(
        HttpClient http,
        KickOAuthOptions options,
        string oAuthBaseUrl = KickClientOptions.DefaultOAuthBaseUrl,
        TimeProvider? timeProvider = null,
        Func<KickTokenResponse, CancellationToken, Task>? tokenRefreshed = null
    )
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        _http = http;
        _options = options;
        _oAuthBaseUrl = oAuthBaseUrl.TrimEnd('/');
        _timeProvider = timeProvider ?? TimeProvider.System;
        _tokenRefreshed = tokenRefreshed;
    }

    /// <summary>Returns the current access token, refreshing automatically if close to expiry.</summary>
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

            if (_currentToken?.RefreshToken is not { } refreshToken)
            {
                throw new InvalidOperationException(
                    "No valid token available. Call ExchangeCodeAsync first."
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

        Dictionary<string, string> form = new()
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["client_id"] = _options.ClientId,
            ["redirect_uri"] = _options.RedirectUri,
            ["code_verifier"] = codeVerifier,
        };
        if (_options.ClientSecret is not null)
        {
            form["client_secret"] = _options.ClientSecret;
        }

        _currentToken = await PostTokenFormAsync(form, ct).ConfigureAwait(false);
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

        Dictionary<string, string> form = new()
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
        };

        _currentToken = await PostTokenFormAsync(form, ct).ConfigureAwait(false);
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
        using HttpRequestMessage request = new(HttpMethod.Post, $"{_oAuthBaseUrl}/oauth/revoke")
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
        }
    }

    private string? UsableToken() =>
        _currentToken is { } token && token.ExpiresAtUtc > _timeProvider.GetUtcNow().AddMinutes(2)
            ? token.AccessToken
            : null;

    private async Task<KickTokenResponse> RefreshTokenAsync(
        string refreshToken,
        CancellationToken ct
    )
    {
        Dictionary<string, string> form = new()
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
            .PostAsync($"{_oAuthBaseUrl}/oauth/token", content, ct)
            .ConfigureAwait(false);
        _ = response.EnsureSuccessStatusCode();

        KickTokenResponse token = (
            await response
                .Content.ReadFromJsonAsync(KickJsonContext.Default.KickTokenResponse, ct)
                .ConfigureAwait(false)
        )!;
        DateTimeOffset now = _timeProvider.GetUtcNow();
        token.ExpiresAtUtc = now.AddSeconds(token.ExpiresInSeconds);
        token.RefreshExpiresAtUtc = token.RefreshExpiresInSeconds is int seconds
            ? now.AddSeconds(seconds)
            : null;
        return token;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _http.Dispose();
        _refreshGate.Dispose();
    }
}
