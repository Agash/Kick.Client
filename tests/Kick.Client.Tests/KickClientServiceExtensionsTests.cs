using System.Net;
using System.Text;
using Agash.Webhook.Abstractions;
using Kick.Client.Authentication;
using Kick.Client.DependencyInjection;
using Kick.Client.Generated;
using Kick.Client.Generated.Public.V1.Channels;
using Kick.Client.Webhooks;
using Microsoft.Extensions.DependencyInjection;

namespace Kick.Client.Tests;

[TestClass]
public sealed class KickClientServiceExtensionsTests(TestContext testContext)
{
    [TestMethod]
    public async Task AddKickClient_KickIsBusy_RepeatsTheRequest()
    {
        using BusyOnceHandler kick = new();
        ServiceCollection services = new();
        _ = services.AddKickClient(
            new KickOAuthOptions
            {
                ClientId = "client",
                RedirectUri = new Uri("http://localhost/"),
            },
            new KickClientOptions { ApiBaseUrl = new Uri("https://api.kick.test") }
        );
        _ = services
            .AddHttpClient(KickClientServiceExtensions.ApiHttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => kick);
        await using ServiceProvider provider = services.BuildServiceProvider();
        provider
            .GetRequiredService<KickOAuthClient>()
            .SetToken(
                new KickToken { AccessToken = "access", ExpiresAt = DateTimeOffset.MaxValue }
            );

        ChannelsGetResponse? channels = await provider
            .GetRequiredService<KickApiClient>()
            .Public.V1.Channels.GetAsync(cancellationToken: testContext.CancellationToken);

        Assert.IsNotNull(channels);
        Assert.AreEqual(2, kick.Requests);
        Assert.AreEqual("Bearer access", kick.Authorization);
    }

    [TestMethod]
    public void AddKickClient_WithoutAnApp_ReceivesWebhooksOnly()
    {
        ServiceCollection services = new();
        _ = services.AddKickClient();
        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.IsNotNull(
            provider.GetService<IWebhookHandler<KickWebhookEvent, KickWebhookOptions>>()
        );
        Assert.IsNull(provider.GetService<KickApiClient>());
    }

    private sealed class BusyOnceHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }

        public string? Authorization { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Requests++;
            Authorization = request.Headers.Authorization?.ToString();
            HttpResponseMessage response = new(
                Requests == 1 ? HttpStatusCode.TooManyRequests : HttpStatusCode.OK
            )
            {
                RequestMessage = request,
                Content = new StringContent(
                    """{"data":[],"message":"OK"}""",
                    Encoding.UTF8,
                    "application/json"
                ),
            };
            response.Headers.Add("Retry-After", "0");
            return Task.FromResult(response);
        }
    }
}
