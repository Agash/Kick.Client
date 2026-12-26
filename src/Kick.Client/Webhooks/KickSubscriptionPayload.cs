using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>
/// Payload for <see cref="KickEventTypes.SubscriptionNew"/> and
/// <see cref="KickEventTypes.SubscriptionRenewal"/> events.
/// </summary>
public sealed class KickSubscriptionPayload : IKickWebhookPayload
{
    /// <summary>Gets the channel the subscription is for.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets the user who subscribed or renewed.</summary>
    [JsonPropertyName("subscriber")]
    public required KickWebhookUser Subscriber { get; init; }

    /// <summary>Gets subscription duration in months.</summary>
    [JsonPropertyName("duration")]
    public int Duration { get; init; }

    /// <summary>Gets UTC timestamp when the subscription was created or renewed.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets UTC timestamp when the subscription expires.</summary>
    [JsonPropertyName("expires_at")]
    public DateTimeOffset ExpiresAt { get; init; }
}
