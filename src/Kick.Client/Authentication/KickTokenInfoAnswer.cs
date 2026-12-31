using System.Text.Json.Serialization;

namespace Kick.Client.Authentication;

/// <summary>What the introspection endpoint says about a token.</summary>
internal sealed record KickTokenInfoAnswer
{
    [JsonPropertyName("active")]
    public bool Active { get; init; }

    [JsonPropertyName("client_id")]
    public string? ClientId { get; init; }

    [JsonPropertyName("token_type")]
    public KickTokenType? TokenType { get; init; }

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    /// <summary>Gets when it expires, in seconds since 1970.</summary>
    [JsonPropertyName("exp")]
    public long? Exp { get; init; }

    public KickTokenInfo ToInfo() =>
        new()
        {
            IsActive = Active,
            ClientId = ClientId,
            TokenType = TokenType,
            Scopes = Scope?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [],
            ExpiresAt = Exp is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null,
        };
}
