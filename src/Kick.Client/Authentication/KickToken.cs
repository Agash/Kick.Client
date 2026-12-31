namespace Kick.Client.Authentication;

/// <summary>What Kick signs requests in with, and when it ends.</summary>
public sealed record KickToken
{
    /// <summary>Gets the token requests are signed in with.</summary>
    public required string AccessToken { get; init; }

    /// <summary>Gets when the access token expires, by the clock of <see cref="KickOAuthClient"/>.</summary>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>
    /// Gets the token that gets the next one; <see langword="null"/> for the app's own token. It works once: store the
    /// new one after each refresh.
    /// </summary>
    public string? RefreshToken { get; init; }

    /// <summary>
    /// Gets when the refresh token expires; every refresh starts its time again. <see langword="null"/> when Kick did
    /// not say.
    /// </summary>
    public DateTimeOffset? RefreshExpiresAt { get; init; }

    /// <summary>Gets what the token may be used for, from <see cref="KickScopes"/>; empty when Kick does not say.</summary>
    public IReadOnlyList<string> Scopes { get; init; } = [];

    /// <summary>Returns the token without its secrets.</summary>
    /// <returns>When it expires.</returns>
    public override string ToString() => $"{nameof(KickToken)} {{ ExpiresAt = {ExpiresAt:O} }}";
}
