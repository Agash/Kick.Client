namespace Kick.Client.Webhooks;

/// <summary>
/// One delivery of Kick: its headers and its payload, as <see cref="KickWebhookHandler"/> reads them.
/// </summary>
public sealed class KickWebhookEvent
{
    /// <summary>Gets unique message ID provided in the <c>Kick-Event-Message-Id</c> header.</summary>
    public required string MessageId { get; init; }

    /// <summary>
    /// Gets subscription ID provided in the <c>Kick-Event-Subscription-Id</c> header; <see langword="null"/> without one.
    /// </summary>
    public required string? SubscriptionId { get; init; }

    /// <summary>Gets event type string from the <c>Kick-Event-Type</c> header (see <see cref="KickEventTypes"/>).</summary>
    public required string EventType { get; init; }

    /// <summary>
    /// Gets event schema version from the <c>Kick-Event-Version</c> header; <see langword="null"/> when it has no number.
    /// </summary>
    public required int? EventVersion { get; init; }

    /// <summary>Gets UTC timestamp when Kick sent the message, parsed from the <c>Kick-Event-Message-Timestamp</c> header.</summary>
    public required DateTimeOffset MessageTimestamp { get; init; }

    /// <summary>Gets the body as Kick sent and signed it.</summary>
    public required ReadOnlyMemory<byte> RawBody { get; init; }

    /// <summary>
    /// Gets the payload, one of the <c>Kick*Payload</c> types, as <see cref="EventType"/> says;
    /// <see cref="KickUnknownPayload"/> for a type this version does not know.
    /// </summary>
    public required KickWebhookPayload Payload { get; init; }
}
