using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Kick.Client.Authentication;

/// <summary>Helpers for generating RFC 7636 PKCE code_verifier / code_challenge pairs.</summary>
public static class KickPkceFlowHelper
{
    private const int VerifierByteLength = 32;

    /// <summary>Generates a cryptographically random code_verifier string.</summary>
    /// <returns>The verifier; keep it until the code is exchanged.</returns>
    public static string GenerateCodeVerifier()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(VerifierByteLength);
        return Base64UrlEncode(bytes);
    }

    /// <summary>Derives the S256 code_challenge from a <paramref name="codeVerifier"/>.</summary>
    public static string DeriveCodeChallenge(string codeVerifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codeVerifier);
        byte[] hash = SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier));
        return Base64UrlEncode(hash);
    }

    /// <summary>The address that asks the user to sign in, for the Authorization Code flow with PKCE.</summary>
    /// <param name="options">The app.</param>
    /// <param name="codeChallenge">The challenge of the verifier the code is exchanged with.</param>
    /// <param name="state">Comes back with the code, to tell the answer belongs to this request.</param>
    /// <param name="oAuthBaseUrl">The identity server's address; null is Kick's.</param>
    /// <returns>The address to open in the user's browser.</returns>
    public static Uri BuildAuthorizationUrl(
        KickOAuthOptions options,
        string codeChallenge,
        string state,
        Uri? oAuthBaseUrl = null
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(codeChallenge);
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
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
            ("scope", options.Scopes),
            ("code_challenge", codeChallenge),
            ("code_challenge_method", "S256"),
        ];
        return new Uri(
            oAuthBaseUrl ?? KickClientOptions.DefaultOAuthBaseUrl,
            "/oauth/authorize?"
                + string.Join(
                    '&',
                    query.Select(static part => $"{part.Name}={Uri.EscapeDataString(part.Value)}")
                )
        );
    }

    private static string Base64UrlEncode(byte[] bytes) => Base64Url.EncodeToString(bytes);
}
