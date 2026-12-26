namespace Kick.Client;

/// <summary>Where Kick's servers are.</summary>
public sealed class KickClientOptions
{
    /// <summary>Gets the address of Kick's API.</summary>
    public static Uri DefaultApiBaseUrl { get; } = new("https://api.kick.com");

    /// <summary>Gets the address of Kick's identity server.</summary>
    public static Uri DefaultOAuthBaseUrl { get; } = new("https://id.kick.com");

    /// <summary>Gets the API's address. Defaults to <see cref="DefaultApiBaseUrl"/>.</summary>
    public Uri ApiBaseUrl { get; init; } = DefaultApiBaseUrl;

    /// <summary>Gets the identity server's address. Defaults to <see cref="DefaultOAuthBaseUrl"/>.</summary>
    public Uri OAuthBaseUrl { get; init; } = DefaultOAuthBaseUrl;
}
