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
    /// Gets the OAuth scopes to request, separated by spaces. Defaults to <see cref="KickScopes.WebhookProvider"/>.
    /// Use <see cref="KickScopes.Join"/> or a preset such as <see cref="KickScopes.ChatBot"/>
    /// to construct this value.
    /// </summary>
    public string Scopes { get; init; } = KickScopes.WebhookProvider;

    /// <summary>
    /// Creates a <see cref="KickOAuthOptions"/> pre-configured with <see cref="KickScopes.ChatBot"/> scopes.
    /// </summary>
    /// <param name="clientId">OAuth client ID registered at <c>https://kick.com/settings/developers</c>.</param>
    /// <param name="redirectUri">Redirect URI registered with the application.</param>
    /// <returns>A new <see cref="KickOAuthOptions"/> instance for chat bot use.</returns>
    public static KickOAuthOptions ForChatBot(string clientId, Uri redirectUri) =>
        new()
        {
            ClientId = clientId,
            RedirectUri = redirectUri,
            Scopes = KickScopes.ChatBot,
        };

    /// <summary>
    /// Creates a <see cref="KickOAuthOptions"/> pre-configured with <see cref="KickScopes.WebhookProvider"/> scopes.
    /// </summary>
    /// <param name="clientId">OAuth client ID registered at <c>https://kick.com/settings/developers</c>.</param>
    /// <param name="redirectUri">Redirect URI registered with the application.</param>
    /// <returns>A new <see cref="KickOAuthOptions"/> instance for webhook-based provider use.</returns>
    public static KickOAuthOptions ForWebhookProvider(string clientId, Uri redirectUri) =>
        new()
        {
            ClientId = clientId,
            RedirectUri = redirectUri,
            Scopes = KickScopes.WebhookProvider,
        };
}
