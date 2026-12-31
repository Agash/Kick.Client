using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Kick.Client.Authentication;

namespace Kick.Client.Tests.Authentication;

[TestClass]
public sealed class KickAuthorizationTests
{
    private static readonly KickOAuthOptions _options = new()
    {
        ClientId = "client-123",
        RedirectUri = new Uri("https://example.test/callback"),
        Scopes = [KickScopes.UserRead, KickScopes.ChannelRead],
    };

    [TestMethod]
    public void Create_AsksForACodeWithTheS256ChallengeOfTheVerifier()
    {
        var signIn = KickAuthorization.Create(_options, "state-xyz");

        Dictionary<string, string> query = QueryOf(signIn.Address);
        Assert.AreEqual("id.kick.com", signIn.Address.Host);
        Assert.AreEqual("/oauth/authorize", signIn.Address.AbsolutePath);
        Assert.AreEqual("code", query["response_type"]);
        Assert.AreEqual("client-123", query["client_id"]);
        Assert.AreEqual("https://example.test/callback", query["redirect_uri"]);
        Assert.AreEqual("user:read channel:read", query["scope"]);
        Assert.AreEqual("state-xyz", query["state"]);
        Assert.AreEqual("S256", query["code_challenge_method"]);

        // RFC 7636 section 4.2.
        Assert.AreEqual(
            Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(signIn.CodeVerifier))),
            query["code_challenge"]
        );
    }

    [TestMethod]
    public void Create_Verifier_IsWithinRfc7636AndNeverShown()
    {
        var signIn = KickAuthorization.Create(_options);

        // RFC 7636 section 4.1: 43 to 128 unreserved characters.
        Assert.IsInRange(43, 128, signIn.CodeVerifier.Length);
        Assert.IsTrue(
            signIn.CodeVerifier.All(static c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
        );
        Assert.DoesNotContain(signIn.CodeVerifier, signIn.Address.AbsoluteUri);
        Assert.DoesNotContain(signIn.CodeVerifier, signIn.ToString());
    }

    [TestMethod]
    public void Create_EachTime_HasItsOwnStateAndVerifier()
    {
        KickAuthorization[] signIns =
        [
            .. Enumerable.Range(0, 32).Select(_ => KickAuthorization.Create(_options)),
        ];

        Assert.AreAllDistinct(signIns.Select(static s => s.CodeVerifier).ToArray());
        Assert.AreAllDistinct(signIns.Select(static s => s.State).ToArray());
        Assert.AreEqual(signIns[0].State, QueryOf(signIns[0].Address)["state"]);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Create_BlankState_Throws(string state) =>
        Assert.Throws<ArgumentException>(() => KickAuthorization.Create(_options, state));

    [TestMethod]
    public void Create_OtherServer_IsAsked() =>
        Assert.StartsWith(
            "https://id.kick.test/oauth/authorize?",
            KickAuthorization
                .Create(_options, oAuthBaseUrl: new Uri("https://id.kick.test/"))
                .Address.AbsoluteUri
        );

    // Kick's sign-in page changes the first 127.0.0.1 it finds.
    [TestMethod]
    public void Create_LoopbackRedirect_PutsTheWorkaroundFirst()
    {
        KickOAuthOptions options = new()
        {
            ClientId = "client-123",
            RedirectUri = new Uri("http://127.0.0.1:5200/callback"),
        };

        Assert.StartsWith(
            "https://id.kick.com/oauth/authorize?redirect=127.0.0.1&",
            KickAuthorization.Create(options).Address.AbsoluteUri
        );
    }

    private static Dictionary<string, string> QueryOf(Uri address) =>
        address
            .Query.TrimStart('?')
            .Split('&')
            .Select(static part => part.Split('='))
            .ToDictionary(
                static part => part[0],
                static part => Uri.UnescapeDataString(part[1]),
                StringComparer.Ordinal
            );
}
