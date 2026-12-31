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

    private const string Redemption = """
        {"id":"r-1","user_input":"hi","status":"STATUS","redeemed_at":"2026-01-02T03:04:05Z","reward":{"id":"w-1","title":"Hydrate","cost":100,"description":"Drink"},"redeemer":{"is_anonymous":false,"user_id":5,"username":"fan","channel_slug":"fan"},"broadcaster":{"is_anonymous":false,"user_id":1,"username":"streamer","channel_slug":"streamer"}}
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
    [DataRow("pending", KickRedemptionStatus.Pending)]
    [DataRow("accepted", KickRedemptionStatus.Accepted)]
    [DataRow("rejected", KickRedemptionStatus.Rejected)]
    [DataRow("expired", KickRedemptionStatus.Unknown)]
    [DataRow("2", KickRedemptionStatus.Unknown)]
    public async Task HandleAsync_Redemption_ReadsAStatusEvenWhenItIsNew(
        string status,
        KickRedemptionStatus expected
    )
    {
        using var kick = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(kick)));
        string body = Redemption.Replace("STATUS", status, StringComparison.Ordinal);

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(
            keys,
            kick,
            body,
            KickEventTypes.RewardRedemptionUpdated
        );

        Assert.IsNotNull(result.Event);
        KickRewardRedemptionPayload payload = Assert.IsInstanceOfType<KickRewardRedemptionPayload>(
            result.Event.Payload
        );
        Assert.AreEqual(expected, payload.Status);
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
    [DataRow("channel.something.new", "{", false)]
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
    [DataRow("""{"broadcaster":{"user_id":7},"points":3}""", 7L)]
    [DataRow("""{"broadcaster":"me","points":3}""", null)]
    [DataRow("[3]", null)]
    public async Task HandleAsync_NewEventType_HandsOnWhatKickSent(string body, long? broadcaster)
    {
        using var kick = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(kick)));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(
            keys,
            kick,
            body,
            "channel.something.new"
        );

        Assert.IsTrue(result.IsAuthenticated);
        Assert.IsFalse(result.IsKnownEvent);
        Assert.IsNotNull(result.Event);
        Assert.AreEqual("channel.something.new", result.Event.EventType);
        KickUnknownPayload payload = Assert.IsInstanceOfType<KickUnknownPayload>(
            result.Event.Payload
        );
        Assert.AreEqual(body, payload.Data.GetRawText());
        long? userId = payload.Broadcaster?.UserId;
        Assert.AreEqual(broadcaster, userId);
    }

    [TestMethod]
    public async Task HandleAsync_GiftWithEmptyPicture_ReadsTimeAndNoAddress()
    {
        using var kick = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(kick)));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(
            keys,
            kick,
            """{"sender":{"user_id":5000000000,"username":"fan","profile_picture":""},"gift":{"amount":500,"message":"w","pinned_time_seconds":600},"created_at":"2026-01-02T03:04:05Z"}""",
            KickEventTypes.KicksGifted
        );

        Assert.IsNotNull(result.Event);
        Assert.AreEqual(1, result.Event.EventVersion);
        Assert.IsNull(result.Event.SubscriptionId);
        KickKicksGiftedPayload payload = Assert.IsInstanceOfType<KickKicksGiftedPayload>(
            result.Event.Payload
        );
        Assert.IsNull(payload.Sender.ProfilePicture);
        Assert.AreEqual(5_000_000_000, payload.Sender.UserId);
        Assert.AreEqual(TimeSpan.FromMinutes(10), payload.Gift.PinnedTime);
        Assert.AreEqual(string.Empty, payload.Gift.Name);
    }

    [TestMethod]
    public async Task HandleAsync_MessageWithoutEmotesAndBadges_HasEmptyLists()
    {
        using var kick = RSA.Create(2048);
        using KickPublicKeyProvider keys = new(_ => Task.FromResult(Pem(kick)));

        WebhookHandleResult<KickWebhookEvent> result = await HandleAsync(
            keys,
            kick,
            """{"message_id":"m-1","sender":{"user_id":5,"profile_picture":"https://example.com/fan.jpg","identity":{"username_color":"#FF5733","badges":null}},"content":"hi","emotes":null,"created_at":"2026-01-02T03:04:05Z"}""",
            KickEventTypes.ChatMessageSent
        );

        Assert.IsNotNull(result.Event);
        KickChatMessagePayload message = Assert.IsInstanceOfType<KickChatMessagePayload>(
            result.Event.Payload
        );
        Assert.IsEmpty(message.Emotes);
        Assert.IsNotNull(message.Sender.Identity);
        Assert.IsEmpty(message.Sender.Identity.Badges);
        Assert.AreEqual(new Uri("https://example.com/fan.jpg"), message.Sender.ProfilePicture);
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
