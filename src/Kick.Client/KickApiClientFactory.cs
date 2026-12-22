using Kick.Client.Authentication;
using Kick.Client.Generated;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Kick.Client;

/// <summary>Creates the generated API client.</summary>
public static class KickApiClientFactory
{
    /// <summary>Creates a client whose requests carry the current access token, refreshed when it is about to expire.</summary>
    /// <param name="http">Sends the requests. The caller owns it.</param>
    /// <param name="oauth">Holds the token.</param>
    /// <param name="baseUrl">The API's address.</param>
    public static KickApiClient Create(
        HttpClient http,
        KickOAuthClient oauth,
        string baseUrl = KickClientOptions.DefaultApiBaseUrl
    )
    {
        ArgumentNullException.ThrowIfNull(oauth);
        return Create(
            http,
            new KickBearerAuthenticationProvider(oauth.GetAccessTokenAsync),
            baseUrl
        );
    }

    /// <summary>
    /// Creates a client that is not signed in, for the endpoints that need no token, such as the public key webhooks
    /// are verified with.
    /// </summary>
    /// <param name="http">Sends the requests. The caller owns it.</param>
    /// <param name="baseUrl">The API's address.</param>
    public static KickApiClient CreateAnonymous(
        HttpClient http,
        string baseUrl = KickClientOptions.DefaultApiBaseUrl
    ) => Create(http, new AnonymousAuthenticationProvider(), baseUrl);

    private static KickApiClient Create(
        HttpClient http,
        IAuthenticationProvider authentication,
        string baseUrl
    )
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return new KickApiClient(
            new HttpClientRequestAdapter(authentication, httpClient: http)
            {
                BaseUrl = baseUrl.TrimEnd('/'),
            }
        );
    }
}
