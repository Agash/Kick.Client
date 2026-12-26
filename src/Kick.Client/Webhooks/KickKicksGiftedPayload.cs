using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.KicksGifted"/> event.</summary>
public sealed class KickKicksGiftedPayload : IKickWebhookPayload
{
    /// <summary>Gets the channel broadcaster in whose channel the KICKs were gifted.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets the user who sent the KICKs gift.</summary>
    [JsonPropertyName("sender")]
    public required KickWebhookUser Sender { get; init; }

    /// <summary>Gets information about the gift (amount, type, etc.).</summary>
    [JsonPropertyName("gift")]
    public required KickGiftInfo Gift { get; init; }

    /// <summary>Gets UTC timestamp when the gift was sent.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; init; }
}
