namespace Kick.Client.Webhooks;

/// <summary>Options controlling Kick webhook validation behaviour.</summary>
public sealed class KickWebhookOptions
{
    /// <summary>
    /// A fixed key (PEM) to verify signatures with, for tests. Null, the default, uses the key Kick publishes.
    /// </summary>
    public string? PublicKeyPem { get; set; }

    /// <summary>
    /// When <see langword="true"/> (default), requests with an invalid or missing RSA signature
    /// are rejected with HTTP 401.
    /// </summary>
    public bool RequireValidSignature { get; set; } = true;
}
