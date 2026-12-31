using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>
/// Payload for <see cref="KickEventTypes.SubscriptionNew"/> and
/// <see cref="KickEventTypes.SubscriptionRenewal"/> events.
/// </summary>
public sealed class KickSubscriptionPayload : KickWebhookPayload
{
    /// <summary>Gets the user who subscribed or renewed.</summary>
    [JsonPropertyName("subscriber")]
    public required KickWebhookUser Subscriber { get; init; }

    /// <summary>Gets how long the subscription lasts, in months.</summary>
    [JsonPropertyName("duration")]
    public int DurationInMonths { get; init; }

    /// <summary>Gets UTC timestamp when the subscription was created or renewed.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets UTC timestamp when the subscription expires.</summary>
    [JsonPropertyName("expires_at")]
    public DateTimeOffset ExpiresAt { get; init; }
}
