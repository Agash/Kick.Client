using System.Net;
using System.Text;
using System.Text.Json;
using Kick.Client.Generated;
using Kick.Client.Webhooks;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Kick.Client.Tests;

[TestClass]
public sealed class KickSubscriptionClientTests(TestContext testContext)
{
    [TestMethod]
    public async Task SubscribeAsync_SendsTheEventListOfTheContract()
    {
        using Api api = new(
            """{"data":[{"name":"chat.message.sent","version":1,"subscription_id":"01A"},{"name":"kicks.gifted","version":1,"error":"limit reached"}],"message":"OK"}"""
        );

        IReadOnlyList<KickSubscriptionResult> results = await api.Subscriptions.SubscribeAsync(
            [KickEventTypes.ChatMessageSent, KickEventTypes.KicksGifted],
            123,
            testContext.CancellationToken
        );

        Assert.AreEqual("POST /public/v1/events/subscriptions", api.Requests[0].Line);
        using var body = JsonDocument.Parse(api.Requests[0].Body);
        Assert.AreEqual("webhook", body.RootElement.GetProperty("method").GetString());
        Assert.AreEqual(123, body.RootElement.GetProperty("broadcaster_user_id").GetInt32());
        JsonElement events = body.RootElement.GetProperty("events");
        Assert.AreEqual(2, events.GetArrayLength());
        Assert.AreEqual("chat.message.sent", events[0].GetProperty("name").GetString());
        Assert.AreEqual(1, events[0].GetProperty("version").GetInt32());
        Assert.AreEqual(new KickSubscriptionResult("chat.message.sent", "01A", null), results[0]);
        Assert.AreEqual("limit reached", results[1].Error);
        Assert.IsFalse(results[1].IsSuccess);
    }

    [TestMethod]
    public async Task SubscribeAsync_EventWithoutAnswer_IsReportedAsFailed()
    {
        using Api api = new("""{"data":[],"message":"OK"}""");

        IReadOnlyList<KickSubscriptionResult> results = await api.Subscriptions.SubscribeAsync(
            [KickEventTypes.ChannelFollowed],
            ct: testContext.CancellationToken
        );

        Assert.IsFalse(results.Single().IsSuccess);
    }

    [TestMethod]
    public async Task EnsureSubscribedAsync_OnlyAsksForWhatIsMissing()
    {
        using Api api = new(
            """{"data":[{"id":"01A","event":"chat.message.sent","version":1,"broadcaster_user_id":123,"method":"webhook"}],"message":"OK"}""",
            """{"data":[{"name":"channel.followed","version":1,"subscription_id":"01B"}],"message":"OK"}"""
        );

        IReadOnlyList<KickSubscriptionResult> results =
            await api.Subscriptions.EnsureSubscribedAsync(
                [KickEventTypes.ChatMessageSent, KickEventTypes.ChannelFollowed],
                123,
                testContext.CancellationToken
            );

        Assert.AreEqual(
            "GET /public/v1/events/subscriptions?broadcaster_user_id=123",
            api.Requests[0].Line
        );
        Assert.DoesNotContain("chat.message.sent", api.Requests[1].Body);
        CollectionAssert.AreEquivalent(
            (string[])["01A", "01B"],
            results.Select(static r => r.SubscriptionId).ToArray()
        );
    }

    [TestMethod]
    public async Task UnsubscribeAsync_SendsEachId()
    {
        using Api api = new("");

        await api.Subscriptions.UnsubscribeAsync(["01A", "01B"], testContext.CancellationToken);

        Assert.AreEqual(
            "DELETE /public/v1/events/subscriptions?id=01A&id=01B",
            api.Requests[0].Line
        );
    }

    private sealed class Api : HttpMessageHandler
    {
        private readonly Queue<string> _responses;

        public Api(params string[] responses)
        {
            _responses = new Queue<string>(responses);
            Subscriptions = new KickSubscriptionClient(
                new KickApiClient(
                    new HttpClientRequestAdapter(
                        new AnonymousAuthenticationProvider(),
                        httpClient: new HttpClient(this, disposeHandler: false)
                    )
                )
            );
        }

        public KickSubscriptionClient Subscriptions { get; }

        public List<(string Line, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            string body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(($"{request.Method} {request.RequestUri!.PathAndQuery}", body));
            string response = _responses.Dequeue();
            return new HttpResponseMessage(
                response.Length == 0 ? HttpStatusCode.NoContent : HttpStatusCode.OK
            )
            {
                Content = new StringContent(response, Encoding.UTF8, "application/json"),
            };
        }
    }
}
