using System.Net;
using System.Text;
using Kick.Client.Authentication;

namespace Kick.Client.Tests.Authentication;

[TestClass]
public sealed class KickOAuthClientTests(TestContext testContext)
{
    private const string TokenJson = """
        {"access_token":"access","token_type":"Bearer","expires_in":7200,"refresh_token":"refresh","refresh_expires_in":2592000}
        """;

    [TestMethod]
    public async Task RevokeTokenAsync_SendsTheTokenAsFormWithClientCredentials()
    {
        using RecordingHandler handler = new(HttpStatusCode.OK);
        using KickOAuthClient client = Create(handler, secret: "s:cret");

        await client.RevokeTokenAsync("a token", testContext.CancellationToken);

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

        await client.RevokeTokenAsync(revoked, testContext.CancellationToken);

        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () =>
            await client.GetAccessTokenAsync(testContext.CancellationToken)
        );
    }

    [TestMethod]
    public async Task RevokeTokenAsync_KickFails_KeepsTheToken()
    {
        using RecordingHandler handler = new(HttpStatusCode.ServiceUnavailable);
        using KickOAuthClient client = Create(handler);
        SeedToken(client);

        _ = await Assert.ThrowsExactlyAsync<HttpRequestException>(() =>
            client.RevokeTokenAsync("access", testContext.CancellationToken)
        );

        Assert.AreEqual("access", await client.GetAccessTokenAsync(testContext.CancellationToken));
    }

    [TestMethod]
    public async Task RevokeTokenAsync_NoClientSecret_Throws()
    {
        using RecordingHandler handler = new(HttpStatusCode.OK);
        using KickOAuthClient client = Create(handler, secret: null);

        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            client.RevokeTokenAsync("access", testContext.CancellationToken)
        );
    }

    [TestMethod]
    public async Task IntrospectAsync_ReadsWhatTheTokenIs()
    {
        using RecordingHandler handler = new(
            HttpStatusCode.OK,
            """{"data":{"active":true,"client_id":"client","token_type":"user","scope":"user:read chat:write","exp":1767323045},"message":"OK"}"""
        );
        using KickOAuthClient client = Create(handler);

        KickTokenInfo info = await client.IntrospectAsync("access", testContext.CancellationToken);

        Assert.AreEqual("https://id.kick.com/oauth/token/introspect", handler.Url);
        Assert.AreEqual("Bearer access", handler.Authorization);
        Assert.IsTrue(info.IsActive);
        Assert.AreEqual("user", info.TokenType);
        Assert.AreEqual(FixedClock.Now, info.ExpiresAt);
    }

    [TestMethod]
    public async Task ExchangeCodeAsync_MeasuresBothLifetimesFromTheClock()
    {
        using RecordingHandler handler = new(HttpStatusCode.OK, TokenJson);
        using KickOAuthClient client = Create(handler);

        KickTokenResponse token = await client.ExchangeCodeAsync(
            "code",
            "verifier",
            testContext.CancellationToken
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
            new KickOAuthOptions
            {
                ClientId = "client",
                RedirectUri = new Uri("http://localhost/"),
            },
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
                .Select(_ => client.GetAccessTokenAsync(testContext.CancellationToken).AsTask())
        );

        Assert.IsTrue(tokens.All(static token => token == "access"));
        Assert.AreEqual(1, handler.Count);
        Assert.AreSequenceEqual(["refresh"], stored);
    }

    [TestMethod]
    public async Task GetAccessTokenAsync_ExpiredAppToken_AsksForAnother()
    {
        using RecordingHandler handler = new(
            HttpStatusCode.OK,
            """{"access_token":"app","token_type":"Bearer","expires_in":60}"""
        );
        using KickOAuthClient client = Create(handler);
        _ = await client.GetAppTokenAsync(testContext.CancellationToken);

        string token = await client.GetAccessTokenAsync(testContext.CancellationToken);

        Assert.AreEqual("app", token);
        Assert.AreEqual(2, handler.Count);
        Assert.IsNotNull(handler.Body);
        Assert.Contains("grant_type=client_credentials", handler.Body);
    }

    private static KickOAuthClient Create(HttpMessageHandler handler, string? secret = "secret") =>
        new(
            new HttpClient(handler, disposeHandler: false),
            new KickOAuthOptions
            {
                ClientId = "client",
                ClientSecret = secret,
                RedirectUri = new Uri("http://localhost/"),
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
            Body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
