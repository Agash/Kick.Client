using Kick.Client.Authentication;
using Kick.Client.Generated;
using Kick.Client.Webhooks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Kick.Client.DependencyInjection;

/// <summary><see cref="IServiceCollection"/> extensions for registering Kick client services.</summary>
public static class KickClientServiceExtensions
{
    private const string HttpClientName = "Kick.Client";

    /// <summary>
    /// Registers <see cref="KickOAuthClient"/>, the generated <see cref="KickApiClient"/> signed in through it,
    /// <see cref="KickSubscriptionClient"/> and <see cref="KickWebhookHandler"/>.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="oauthOptions">The app's credentials. Null when only webhooks are received.</param>
    /// <param name="options">The API's addresses. Null uses Kick's.</param>
    /// <param name="webhookOptions">How webhooks are verified. Null uses the defaults.</param>
    public static IServiceCollection AddKickClient(
        this IServiceCollection services,
        KickOAuthOptions? oauthOptions = null,
        KickClientOptions? options = null,
        KickWebhookOptions? webhookOptions = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        KickClientOptions addresses = options ?? new KickClientOptions();

        _ = services.AddHttpClient(HttpClientName);
        _ = services.AddSingleton(addresses);
        _ = services.AddSingleton(webhookOptions ?? new KickWebhookOptions());
        _ = services.AddSingleton(provider =>
            KickPublicKeyProvider.FromApi(
                new KickApiClient(
                    new HttpClientRequestAdapter(
                        new AnonymousAuthenticationProvider(),
                        httpClient: CreateHttpClient(provider)
                    )
                    {
                        BaseUrl = addresses.ApiBaseUrl.TrimEnd('/'),
                    }
                ),
                provider.GetService<TimeProvider>()
            )
        );
        _ = services.AddSingleton<KickWebhookHandler>();

        if (oauthOptions is null)
        {
            return services;
        }

        _ = services.AddSingleton(oauthOptions);

        // One instance: it holds the token the API client signs in with.
        _ = services.AddSingleton(provider => new KickOAuthClient(
            CreateHttpClient(provider),
            oauthOptions,
            addresses.OAuthBaseUrl,
            provider.GetService<TimeProvider>()
        ));
        _ = services.AddSingleton(provider =>
            KickApiClientFactory.Create(
                CreateHttpClient(provider),
                provider.GetRequiredService<KickOAuthClient>(),
                addresses.ApiBaseUrl
            )
        );
        _ = services.AddSingleton<KickSubscriptionClient>();
        return services;
    }

    private static HttpClient CreateHttpClient(IServiceProvider provider) =>
        provider.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);
}
