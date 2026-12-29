using System.Security.Cryptography;
using System.Text;
using Agash.Webhook.Abstractions;
using Kick.Client.Webhooks;

namespace Kick.Client.Tests.Webhooks;

[TestClass]
public sealed class KickWebhookHandlerTests(TestContext testContext)
{
    private const string Follow = """
        {"broadcaster":{"is_anonymous":false,"user_id":123456789,"username":"broadcaster_name","channel_slug":"broadcaster_channel","identity":null},"follower":{"is_anonymous":false,"user_id":987654321,"username":"follower_name","channel_slug":"follower_channel","identity":null}}
        """;

    [TestMethod]
    public async Task HandleAsync_SignedByKick_ReturnsTheEvent()
    {
        using var kick = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(kick)));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(keys, kick, Follow);

        Assert.IsTrue(result.IsAuthenticated);
        Assert.IsNotNull(result.Event);
        KickChannelFollowedPayload payload = Assert.IsInstanceOfType<KickChannelFollowedPayload>(
            result.Event.Payload
        );
        Assert.AreEqual("follower_name", payload.Follower.Username);
    }

    [TestMethod]
    public async Task HandleAsync_SignedBySomeoneElse_IsRejected()
    {
        using var kick = RSA.Create(2048);
        using var other = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(kick)));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(keys, other, Follow);

        Assert.IsFalse(result.IsAuthenticated);
        Assert.AreEqual(401, result.Response.StatusCode);
    }

    [TestMethod]
    public async Task HandleAsync_KickRotatedItsKey_ReadsTheNewOne()
    {
        using var before = RSA.Create(2048);
        using var after = RSA.Create(2048);
        ManualClock clock = new();
        RSA published = before;
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(published)), clock);
        _ = await HandleAsync(keys, before, Follow);

        published = after;
        clock.Advance(KickPublicKeyProvider.RefreshInterval);
        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(keys, after, Follow);

        Assert.IsTrue(result.IsAuthenticated);
    }

    [TestMethod]
    public async Task HandleAsync_ManyForgedRequests_AskKickOnlyOncePerInterval()
    {
        using var kick = RSA.Create(2048);
        using var other = RSA.Create(2048);
        int fetches = 0;
        using KickPublicKeyProvider keys = new(
            _ =>
            {
                fetches++;
                return Task.FromResult(Pem(kick));
            },
            new ManualClock()
        );

        for (int i = 0; i < 5; i++)
        {
            _ = await HandleAsync(keys, other, Follow);
        }

        Assert.AreEqual(1, fetches);
    }

    [TestMethod]
    public async Task HandleAsync_KeyUnavailable_AsksKickToSendAgain()
    {
        using var kick = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => throw new HttpRequestException("offline"));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(keys, kick, Follow);

        Assert.IsFalse(result.IsAuthenticated);
        Assert.AreEqual(503, result.Response.StatusCode);
    }

    [TestMethod]
    [DataRow("channel.followed", "{\"follower\":5}", true)]
    [DataRow(
        "channel.followed",
        """{"follower":{"user_id":1,"user_id":2}}""",
        true,
        DisplayName = "A key twice"
    )]
    [DataRow("channel.something.new", "{}", false)]
    public async Task HandleAsync_PayloadNotUsable_SaysWhy(string type, string body, bool known)
    {
        using var kick = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(kick)));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(keys, kick, body, type);

        Assert.IsTrue(result.IsAuthenticated);
        Assert.AreEqual(known, result.IsKnownEvent);
        Assert.IsNull(result.Event);
        Assert.Contains(type, result.FailureReason ?? string.Empty);
    }

    [TestMethod]
    public async Task HandleAsync_SignatureNotRequired_ReadsTheEventAsUnauthenticated()
    {
        using var other = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => throw new HttpRequestException("offline"));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(
            keys,
            other,
            Follow,
            options: new KickWebhookOptions { RequireValidSignature = false }
        );

        Assert.IsFalse(result.IsAuthenticated);
        Assert.IsNotNull(result.Event);
        Assert.AreEqual(200, result.Response.StatusCode);
    }

    private static string Pem(RSA key) => key.ExportSubjectPublicKeyInfoPem();

    private Task<WebhookHandleResult<KickWebhookEvent>> HandleAsync(
        KickPublicKeyProvider keys,
        RSA signer,
        string body,
        string type = KickEventTypes.ChannelFollowed,
        KickWebhookOptions? options = null
    )
    {
        const string Id = "01KBHE78QE4HZY1617DK5FC7YD";
        const string SentAt = "2026-01-14T16:08:06Z";
        byte[] signature = signer.SignData(
            Encoding.UTF8.GetBytes($"{Id}.{SentAt}.{body}"),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1
        );
        WebhookRequest request = new()
        {
            Method = "POST",
            Path = "/kick",
            ContentType = "application/json",
            Headers = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [KickWebhookHeaders.MessageId] = [Id],
                [KickWebhookHeaders.MessageTimestamp] = [SentAt],
                [KickWebhookHeaders.EventType] = [type],
                [KickWebhookHeaders.EventVersion] = ["1"],
                [KickWebhookHeaders.Signature] = [Convert.ToBase64String(signature)],
            },
            Body = Encoding.UTF8.GetBytes(body),
        };
        return new KickWebhookHandler(keys).HandleAsync(
            request,
            options ?? new KickWebhookOptions(),
            testContext.CancellationToken
        );
    }

    private sealed class ManualClock : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _ticks;

        public void Advance(TimeSpan by) => _ticks += by.Ticks;
    }
}
