namespace Kick.Client.Authentication;

/// <summary>OAuth 2.1 / PKCE configuration for Kick.</summary>
public sealed class KickOAuthOptions
{
    /// <summary>Gets the OAuth client ID registered at <c>https://kick.com/settings/developers</c>.</summary>
    public required string ClientId { get; init; }

    /// <summary>Gets the OAuth client secret; null for a public client that uses only PKCE.</summary>
    public string? ClientSecret { get; init; }

    /// <summary>
    /// Gets the address Kick returns the user to. It must be exactly one of those registered for the app.
    /// </summary>
    public required Uri RedirectUri { get; init; }

    /// <summary>
    /// Gets what the user is asked for, from <see cref="KickScopes"/>. Defaults to
    /// <see cref="KickScopes.WebhookProvider"/>.
    /// </summary>
    public IReadOnlyList<string> Scopes { get; init; } = KickScopes.WebhookProvider;
}
