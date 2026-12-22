namespace Kick.Client;

/// <summary>Configuration for Kick API clients.</summary>
public sealed class KickClientOptions
{
    /// <summary>The address of the Kick API.</summary>
    public const string DefaultApiBaseUrl = "https://api.kick.com";

    /// <summary>The address of the Kick identity server.</summary>
    public const string DefaultOAuthBaseUrl = "https://id.kick.com";

    /// <summary>Base URL for the Kick API. Defaults to <see cref="DefaultApiBaseUrl"/>.</summary>
    public string ApiBaseUrl { get; set; } = DefaultApiBaseUrl;

    /// <summary>Base URL for the Kick identity server. Defaults to <see cref="DefaultOAuthBaseUrl"/>.</summary>
    public string OAuthBaseUrl { get; set; } = DefaultOAuthBaseUrl;
}
