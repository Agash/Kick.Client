using Agash.Webhook.Abstractions;
using Kick.Client.Authentication;
using Kick.Client.Generated;
using Kick.Client.Webhooks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Kick.Client.DependencyInjection;

/// <summary><see cref="IServiceCollection"/> extensions for registering Kick client services.</summary>
public static class KickClientServiceExtensions
{
    /// <summary>
    /// The name of the HTTP client the API is called with. It repeats a request when Kick is busy. Configure it further
    /// (proxy, primary handler) with <c>AddHttpClient</c> after <see cref="AddKickClient"/>.
    /// </summary>
    public const string ApiHttpClientName = "Kick.Client.Api";

    /// <summary>
    /// The name of the HTTP client that signs in and reads the public key webhooks are verified with. It repeats
    /// nothing: a refresh token works once, and a webhook waits for the key.
    /// </summary>
    public const string HttpClientName = "Kick.Client";

    // Singletons keep their HttpClient, so the connections are renewed instead of the handler to follow DNS changes.
    private static readonly TimeSpan _connectionLifetime = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Registers <see cref="KickOAuthClient"/>, the generated <see cref="KickApiClient"/> signed in through it,
    /// <see cref="KickSubscriptionClient"/> and the webhook handler.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="oauthOptions">The app's credentials. Null when only webhooks are received.</param>
    /// <param name="options">The API's addresses. Null uses Kick's.</param>
    /// <param name="tokenRefreshed">
    /// Stores a refreshed token. Kick issues a new refresh token each time, so an app that keeps users signed in across
    /// restarts needs it.
    /// </param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    public static IServiceCollection AddKickClient(
        this IServiceCollection services,
        KickOAuthOptions? oauthOptions = null,
        KickClientOptions? options = null,
        Func<IServiceProvider, KickToken, CancellationToken, Task>? tokenRefreshed = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        KickClientOptions addresses = options ?? new KickClientOptions();

        _ = AddClient(services, HttpClientName);
        _ = AddClient(services, ApiHttpClientName)
            .ConfigureAdditionalHttpMessageHandlers(
                static (handlers, _) =>
                {
                    foreach (
                        DelegatingHandler handler in KiotaClientFactory.CreateDefaultHandlers()
                    )
                    {
                        handlers.Add(handler);
                    }
                }
            );
        _ = services.AddSingleton(addresses);
        _ = services.AddSingleton(provider =>
            KickPublicKeyProvider.FromApi(
                KickApiClientFactory.CreateAnonymous(
                    CreateHttpClient(provider),
                    addresses.ApiBaseUrl
                ),
                provider.GetService<TimeProvider>()
            )
        );
        _ = services.AddSingleton<
            IWebhookHandler<KickWebhookEvent, KickWebhookOptions>,
            KickWebhookHandler
        >();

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
            provider.GetService<TimeProvider>(),
            tokenRefreshed is null
                ? null
                : (token, cancellationToken) => tokenRefreshed(provider, token, cancellationToken)
        ));
        _ = services.AddSingleton(provider =>
            KickApiClientFactory.Create(
                CreateHttpClient(provider, ApiHttpClientName),
                provider.GetRequiredService<KickOAuthClient>(),
                addresses.ApiBaseUrl
            )
        );
        _ = services.AddSingleton<KickSubscriptionClient>();
        return services;
    }

    private static IHttpClientBuilder AddClient(IServiceCollection services, string name) =>
        services
            .AddHttpClient(name)
            .UseSocketsHttpHandler(
                static (handler, _) => handler.PooledConnectionLifetime = _connectionLifetime
            )
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan);

    private static HttpClient CreateHttpClient(
        IServiceProvider provider,
        string name = HttpClientName
    ) => provider.GetRequiredService<IHttpClientFactory>().CreateClient(name);
}
