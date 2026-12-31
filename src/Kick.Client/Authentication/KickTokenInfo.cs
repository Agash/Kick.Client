namespace Kick.Client.Authentication;

/// <summary>What Kick knows about an access token.</summary>
public sealed record KickTokenInfo
{
    /// <summary>Gets a value indicating whether the token is valid.</summary>
    public required bool IsActive { get; init; }

    /// <summary>Gets the client ID of the app the token was issued to.</summary>
    public string? ClientId { get; init; }

    /// <summary>Gets whose token it is.</summary>
    public KickTokenType? TokenType { get; init; }

    /// <summary>Gets what the token may be used for, from <see cref="KickScopes"/>.</summary>
    public IReadOnlyList<string> Scopes { get; init; } = [];

    /// <summary>Gets when the token expires.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }
}
