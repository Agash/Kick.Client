using System.Text.Json.Serialization;

namespace Kick.Client.Authentication;

/// <summary>What Kick knows about an access token.</summary>
public sealed record KickTokenInfo
{
    /// <summary>Gets a value indicating whether the token is valid.</summary>
    [JsonPropertyName("active")]
    public bool IsActive { get; init; }

    /// <summary>Gets the client ID of the app the token was issued to.</summary>
    [JsonPropertyName("client_id")]
    public string? ClientId { get; init; }

    /// <summary>Gets whose token it is: <c>user</c> or <c>app</c>.</summary>
    [JsonPropertyName("token_type")]
    public string? TokenType { get; init; }

    /// <summary>Gets the granted scopes, separated by spaces.</summary>
    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    /// <summary>Gets when the token expires, in seconds since 1970.</summary>
    [JsonPropertyName("exp")]
    public long? ExpiresAtUnixSeconds { get; init; }

    /// <summary>Gets when the token expires.</summary>
    [JsonIgnore]
    public DateTimeOffset? ExpiresAt =>
        ExpiresAtUnixSeconds is long seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
}
