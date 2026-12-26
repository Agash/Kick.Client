namespace Kick.Client.Webhooks;

/// <summary>
/// Fully-resolved Kick webhook event with all headers and a typed payload.
/// Produced by <see cref="KickWebhookHandler"/> after successful RSA signature verification.
/// </summary>
public sealed class KickWebhookEvent
{
    /// <summary>Gets unique message ID provided in the <c>Kick-Event-Message-Id</c> header.</summary>
    public required string MessageId { get; init; }

    /// <summary>Gets subscription ID provided in the <c>Kick-Event-Subscription-Id</c> header.</summary>
    public required string SubscriptionId { get; init; }

    /// <summary>Gets event type string from the <c>Kick-Event-Type</c> header (see <see cref="KickEventTypes"/>).</summary>
    public required string EventType { get; init; }

    /// <summary>Gets event schema version from the <c>Kick-Event-Version</c> header.</summary>
    public required string EventVersion { get; init; }

    /// <summary>Gets UTC timestamp when Kick sent the message, parsed from the <c>Kick-Event-Message-Timestamp</c> header.</summary>
    public required DateTimeOffset MessageTimestamp { get; init; }

    /// <summary>Gets raw JSON body bytes — kept for downstream re-parsing if needed.</summary>
    public required ReadOnlyMemory<byte> RawBody { get; init; }

    /// <summary>
    /// Gets the payload, one of the <c>Kick*Payload</c> types, as <see cref="EventType"/> says.
    /// </summary>
    public required IKickWebhookPayload Payload { get; init; }
}
