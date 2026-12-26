using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.LivestreamMetadataUpdated"/> event.</summary>
public sealed class KickLivestreamMetadataPayload : IKickWebhookPayload
{
    /// <summary>Gets the broadcaster whose stream metadata was updated.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets the updated stream metadata.</summary>
    [JsonPropertyName("metadata")]
    public required KickStreamMetadata Metadata { get; init; }
}
