using System.Net;
using System.Text;
using Kick.Client.Authentication;

namespace Kick.Client.Tests.Authentication;

[TestClass]
public sealed class KickOAuthClientTests
{
    private const string TokenJson = """
        {"access_token":"access","token_type":"Bearer","expires_in":7200,"refresh_token":"refresh","refresh_expires_in":2592000}
        """;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RevokeTokenAsync_SendsTheTokenAsFormWithClientCredentials()
    {
        using RecordingHandler handler = new(HttpStatusCode.OK);
        using KickOAuthClient client = Create(handler, secret: "s:cret");

        await client.RevokeTokenAsync("a token", TestContext.CancellationToken);

        Assert.AreEqual(HttpMethod.Post, handler.Method);
        Assert.AreEqual("https://id.kick.com/oauth/revoke", handler.Url);
        Assert.AreEqual("token=a+token", handler.Body);
        Assert.AreEqual(
            $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes("client:s%3Acret"))}",
            handler.Authorization
        );
    }

    [TestMethod]
    [DataRow("access")]
    [DataRow("refresh")]
    public async Task RevokeTokenAsync_CurrentGrant_ForgetsTheToken(string revoked)
    {
        using RecordingHandler handler = new(HttpStatusCode.OK);
        using KickOAuthClient client = Create(handler);
        SeedToken(client);

        await client.RevokeTokenAsync(revoked, TestContext.CancellationToken);

        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () =>
            await client.GetAccessTokenAsync(TestContext.CancellationToken)
        );
    }

    [TestMethod]
    public async Task RevokeTokenAsync_KickFails_KeepsTheToken()
    {
        using RecordingHandler handler = new(HttpStatusCode.ServiceUnavailable);
        using KickOAuthClient client = Create(handler);
        SeedToken(client);

        _ = await Assert.ThrowsExactlyAsync<HttpRequestException>(() =>
            client.RevokeTokenAsync("access", TestContext.CancellationToken)
        );

        Assert.AreEqual("access", await client.GetAccessTokenAsync(TestContext.CancellationToken));
    }

    [TestMethod]
    public async Task RevokeTokenAsync_NoClientSecret_Throws()
    {
        using RecordingHandler handler = new(HttpStatusCode.OK);
        using KickOAuthClient client = Create(handler, secret: null);

        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            client.RevokeTokenAsync("access", TestContext.CancellationToken)
        );
    }

    [TestMethod]
    public async Task ExchangeCodeAsync_MeasuresBothLifetimesFromTheClock()
    {
        using RecordingHandler handler = new(HttpStatusCode.OK, TokenJson);
        using KickOAuthClient client = Create(handler);

        KickTokenResponse token = await client.ExchangeCodeAsync(
            "code",
            "verifier",
            TestContext.CancellationToken
        );

        Assert.AreEqual(FixedClock.Now.AddHours(2), token.ExpiresAtUtc);
        Assert.AreEqual(FixedClock.Now.AddDays(30), token.RefreshExpiresAtUtc);
    }

    [TestMethod]
    public async Task GetAccessTokenAsync_ConcurrentCallers_RefreshOnceAndStoreTheToken()
    {
        using RecordingHandler handler = new(HttpStatusCode.OK, TokenJson);
        List<string?> stored = [];
        using KickOAuthClient client = new(
            new HttpClient(handler, disposeHandler: false),
            new KickOAuthOptions { ClientId = "client", RedirectUri = "http://localhost/" },
            timeProvider: new FixedClock(),
            tokenRefreshed: async (token, _) =>
            {
                await Task.Yield();
                stored.Add(token.RefreshToken);
            }
        );
        client.SetToken(
            new KickTokenResponse
            {
                AccessToken = "old",
                RefreshToken = "old-refresh",
                ExpiresAtUtc = FixedClock.Now,
            }
        );

        string[] tokens = await Task.WhenAll(
            Enumerable
                .Range(0, 4)
                .Select(_ => client.GetAccessTokenAsync(TestContext.CancellationToken).AsTask())
        );

        Assert.IsTrue(tokens.All(static token => token == "access"));
        Assert.AreEqual(1, handler.Count);
        CollectionAssert.AreEqual((string[])["refresh"], stored);
    }

    private static KickOAuthClient Create(HttpMessageHandler handler, string? secret = "secret") =>
        new(
            new HttpClient(handler, disposeHandler: false),
            new KickOAuthOptions
            {
                ClientId = "client",
                ClientSecret = secret,
                RedirectUri = "http://localhost/",
                Scopes = KickScopes.ReadOnly,
            },
            timeProvider: new FixedClock()
        );

    private static void SeedToken(KickOAuthClient client) =>
        client.SetToken(
            new KickTokenResponse
            {
                AccessToken = "access",
                RefreshToken = "refresh",
                ExpiresAtUtc = FixedClock.Now.AddHours(1),
            }
        );

    private sealed class FixedClock : TimeProvider
    {
        public static DateTimeOffset Now { get; } = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class RecordingHandler(HttpStatusCode status, string body = "")
        : HttpMessageHandler
    {
        public int Count { get; private set; }
        public HttpMethod? Method { get; private set; }
        public string? Url { get; private set; }
        public string? Authorization { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Count++;
            Method = request.Method;
            Url = request.RequestUri?.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
