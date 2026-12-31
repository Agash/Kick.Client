using System.Text.Json.Serialization;

namespace Kick.Client.Authentication;

/// <summary>What <c>POST https://id.kick.com/oauth/token</c> answers. Lifetimes are in seconds.</summary>
internal sealed record KickTokenAnswer
{
    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    [JsonPropertyName("expires_in")]
    public required int ExpiresIn { get; init; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("refresh_expires_in")]
    public int? RefreshExpiresIn { get; init; }

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    /// <summary>The token, its lifetimes counted from <paramref name="now"/>.</summary>
    public KickToken ToToken(DateTimeOffset now) =>
        new()
        {
            AccessToken = AccessToken,
            ExpiresAt = now.AddSeconds(ExpiresIn),
            RefreshToken = RefreshToken,
            RefreshExpiresAt = RefreshExpiresIn is { } seconds ? now.AddSeconds(seconds) : null,
            Scopes = Scope?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [],
        };
}
