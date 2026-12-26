using Kick.Client.Authentication;

namespace Kick.Client.Tests.Authentication;

[TestClass]
public sealed class KickPkceFlowHelperTests
{
    // RFC 7636 appendix B worked example.
    private const string RfcVerifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
    private const string RfcChallenge = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";

    private static readonly KickOAuthOptions _options = new()
    {
        ClientId = "client-123",
        RedirectUri = new Uri("https://example.test/callback"),
        Scopes = "user:read channel:read",
    };

    [TestMethod]
    public void DeriveCodeChallenge_MatchesRfc7636Vector() =>
        Assert.AreEqual(RfcChallenge, KickPkceFlowHelper.DeriveCodeChallenge(RfcVerifier));

    [TestMethod]
    public void DeriveCodeChallenge_IsDeterministic()
    {
        string first = KickPkceFlowHelper.DeriveCodeChallenge(RfcVerifier);
        string second = KickPkceFlowHelper.DeriveCodeChallenge(RfcVerifier);

        Assert.AreEqual(first, second);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void DeriveCodeChallenge_WhenVerifierIsBlank_Throws(string? verifier)
    {
        // ! A caller without nullable checks can pass null.
        string given = verifier!;

        Assert.Throws<ArgumentException>(() => KickPkceFlowHelper.DeriveCodeChallenge(given));
    }

    [TestMethod]
    public void GenerateCodeVerifier_IsBase64UrlWithoutPadding()
    {
        string verifier = KickPkceFlowHelper.GenerateCodeVerifier();

        Assert.DoesNotContain("=", verifier);
        Assert.DoesNotContain("+", verifier);
        Assert.DoesNotContain("/", verifier);
    }

    [TestMethod]
    public void GenerateCodeVerifier_RespectsRfc7636LengthBounds()
    {
        string verifier = KickPkceFlowHelper.GenerateCodeVerifier();

        // RFC 7636 section 4.1 constrains the verifier to 43..128 characters.
        Assert.IsInRange(43, 128, verifier.Length);
    }

    [TestMethod]
    public void GenerateCodeVerifier_ProducesDistinctValues()
    {
        string[] verifiers =
        [
            .. Enumerable.Range(0, 32).Select(_ => KickPkceFlowHelper.GenerateCodeVerifier()),
        ];

        Assert.AreAllDistinct(verifiers);
    }

    [TestMethod]
    public void BuildAuthorizationUrl_IncludesTheS256PkceParameters()
    {
        string address = KickPkceFlowHelper
            .BuildAuthorizationUrl(
                _options,
                RfcChallenge,
                "state-xyz",
                new Uri("https://id.kick.test")
            )
            .AbsoluteUri;

        Assert.Contains($"code_challenge={RfcChallenge}", address);
        Assert.Contains("code_challenge_method=S256", address);
        Assert.Contains("response_type=code", address);
        Assert.Contains("client_id=client-123", address);
        Assert.Contains("state=state-xyz", address);
    }

    [TestMethod]
    public void BuildAuthorizationUrl_PercentEncodesRedirectAndScopes()
    {
        string address = KickPkceFlowHelper
            .BuildAuthorizationUrl(
                _options,
                RfcChallenge,
                "state-xyz",
                new Uri("https://id.kick.test")
            )
            .AbsoluteUri;

        Assert.Contains("redirect_uri=https%3A%2F%2Fexample.test%2Fcallback", address);
        Assert.Contains("scope=user%3Aread%20channel%3Aread", address);
    }

    [TestMethod]
    public void BuildAuthorizationUrl_TrimsTrailingSlashFromBaseUrl()
    {
        string address = KickPkceFlowHelper
            .BuildAuthorizationUrl(
                _options,
                RfcChallenge,
                "state-xyz",
                new Uri("https://id.kick.test/")
            )
            .AbsoluteUri;

        Assert.StartsWith("https://id.kick.test/oauth/authorize?", address);
    }

    [TestMethod]
    public void BuildAuthorizationUrl_WithoutServer_IsKicks() =>
        Assert.AreEqual(
            "id.kick.com",
            KickPkceFlowHelper.BuildAuthorizationUrl(_options, RfcChallenge, "state").Host
        );

    // Kick's sign-in page changes the first 127.0.0.1 it finds.
    [TestMethod]
    public void BuildAuthorizationUrl_LoopbackRedirect_PutsTheWorkaroundFirst()
    {
        KickOAuthOptions options = new()
        {
            ClientId = "client-123",
            RedirectUri = new Uri("http://127.0.0.1:5200/callback"),
        };

        Assert.StartsWith(
            "https://id.kick.com/oauth/authorize?redirect=127.0.0.1&",
            KickPkceFlowHelper.BuildAuthorizationUrl(options, RfcChallenge, "state").AbsoluteUri
        );
    }
}
