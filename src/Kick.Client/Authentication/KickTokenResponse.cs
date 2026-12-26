using System.Text.Json.Serialization;

namespace Kick.Client.Authentication;

/// <summary>Token endpoint response from <c>POST https://id.kick.com/oauth/token</c>.</summary>
public sealed class KickTokenResponse
{
    /// <summary>Gets the OAuth 2.1 access token to be used as a Bearer credential.</summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>Gets refresh token that can be exchanged for a new access token. May be <see langword="null"/> for non-refresh grants.</summary>
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    /// <summary>Gets token type returned by the server (always <c>Bearer</c> for Kick).</summary>
    [JsonPropertyName("token_type")]
    public string TokenType { get; init; } = "Bearer";

    /// <summary>Gets lifetime of the access token in seconds.</summary>
    [JsonPropertyName("expires_in")]
    public int ExpiresInSeconds { get; init; }

    /// <summary>Gets lifetime of the refresh token in seconds; every refresh starts it again.</summary>
    [JsonPropertyName("refresh_expires_in")]
    public int? RefreshExpiresInSeconds { get; init; }

    /// <summary>Gets space-separated list of scopes granted by the token, if returned by the server.</summary>
    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    /// <summary>Gets or sets computed expiry, populated by <see cref="KickOAuthClient"/> after token exchange.</summary>
    [JsonIgnore]
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <summary>
    /// Gets or sets when the refresh token expires, populated by <see cref="KickOAuthClient"/> after token exchange;
    /// <see langword="null"/> when Kick did not state a lifetime.
    /// </summary>
    [JsonIgnore]
    public DateTimeOffset? RefreshExpiresAtUtc { get; set; }
}
