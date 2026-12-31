using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Kick.Client.Authentication;

/// <summary>
/// One sign-in of a user: the authorization code flow with PKCE (RFC 7636). Open <see cref="Address"/> in the user's
/// browser, check that the answer carries <see cref="State"/>, and pass its code with <see cref="CodeVerifier"/> to
/// <see cref="KickOAuthClient.ExchangeCodeAsync"/>.
/// </summary>
public sealed record KickAuthorization
{
    // 32 random bytes, as RFC 7636 section 4.1 recommends.
    private const int SecretBytes = 32;

    private KickAuthorization(Uri address, string state, string codeVerifier)
    {
        Address = address;
        State = state;
        CodeVerifier = codeVerifier;
    }

    /// <summary>Gets the page that asks the user to sign in.</summary>
    public Uri Address { get; }

    /// <summary>Gets what comes back with the code, to tell that the answer belongs to this sign-in.</summary>
    public string State { get; }

    /// <summary>Gets the secret the code is exchanged with. Keep it until then, and never put it in an address.</summary>
    public string CodeVerifier { get; }

    /// <summary>Starts a sign-in.</summary>
    /// <param name="options">The app.</param>
    /// <param name="state">What comes back with the code; <see langword="null"/> for a random one.</param>
    /// <param name="oAuthBaseUrl">The identity server's address; <see langword="null"/> for Kick's.</param>
    /// <returns>The sign-in.</returns>
    public static KickAuthorization Create(
        KickOAuthOptions options,
        string? state = null,
        Uri? oAuthBaseUrl = null
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        state ??= Secret();
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        string verifier = Secret();
        (string Name, string Value)[] query =
        [
            // Kick's sign-in page turns the first 127.0.0.1 in its address into localhost, and then refuses the
            // redirect address as not registered. Its documentation asks for this parameter to take the change.
            .. options.RedirectUri.Host == "127.0.0.1"
                ? [("redirect", "127.0.0.1")]
                : Array.Empty<(string, string)>(),
            ("client_id", options.ClientId),
            ("response_type", "code"),
            ("redirect_uri", options.RedirectUri.OriginalString),
            ("state", state),
            ("scope", string.Join(' ', options.Scopes)),
            ("code_challenge", ChallengeOf(verifier)),
            ("code_challenge_method", "S256"),
        ];
        Uri address = new(
            oAuthBaseUrl ?? KickClientOptions.DefaultOAuthBaseUrl,
            "/oauth/authorize?"
                + string.Join(
                    '&',
                    query.Select(static part => $"{part.Name}={Uri.EscapeDataString(part.Value)}")
                )
        );
        return new KickAuthorization(address, state, verifier);
    }

    /// <summary>Returns the sign-in without its secrets.</summary>
    /// <returns>The server that asks the user.</returns>
    public override string ToString() =>
        $"{nameof(KickAuthorization)} {{ Server = {Address.Host} }}";

    private static string Secret() =>
        Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SecretBytes));

    // RFC 7636 section 4.2.
    private static string ChallengeOf(string verifier) =>
        Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
}
