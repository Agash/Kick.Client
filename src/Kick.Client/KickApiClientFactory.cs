using Kick.Client.Authentication;
using Kick.Client.Generated;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Kick.Client;

/// <summary>Creates the generated API client, signed in through a <see cref="KickOAuthClient"/>.</summary>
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
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(oauth);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        return new KickApiClient(
            new HttpClientRequestAdapter(
                new KickBearerAuthenticationProvider(oauth.GetAccessTokenAsync),
                httpClient: http
            )
            {
                BaseUrl = baseUrl.TrimEnd('/'),
            }
        );
    }
}
