using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.SubscriptionGifts"/> event.</summary>
public sealed class KickSubscriptionGiftsPayload : IKickWebhookPayload
{
    /// <summary>Gets the channel the subscriptions were gifted to.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets the user who sent the gift subscriptions.</summary>
    [JsonPropertyName("gifter")]
    public required KickWebhookUser Gifter { get; init; }

    /// <summary>Gets the users who received the gifted subscriptions.</summary>
    [JsonPropertyName("giftees")]
    public IReadOnlyList<KickWebhookUser>? Giftees { get; init; }

    /// <summary>Gets UTC timestamp when the gifts were sent.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets UTC timestamp when the gifted subscriptions expire.</summary>
    [JsonPropertyName("expires_at")]
    public DateTimeOffset ExpiresAt { get; init; }
}
