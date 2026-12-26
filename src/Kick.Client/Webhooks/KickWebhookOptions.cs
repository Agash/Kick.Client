namespace Kick.Client.Webhooks;

/// <summary>How Kick's deliveries are verified.</summary>
public sealed class KickWebhookOptions
{
    /// <summary>
    /// Gets a fixed key (PEM) to verify signatures with, for tests. Null, the default, uses the key Kick publishes.
    /// </summary>
    public string? PublicKeyPem { get; init; }

    /// <summary>
    /// Gets a value indicating whether deliveries need a valid signature, which is the default. Without the check
    /// their results say that they are not authenticated.
    /// </summary>
    public bool RequireValidSignature { get; init; } = true;
}
