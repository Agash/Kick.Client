using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.LivestreamMetadataUpdated"/> event.</summary>
public sealed class KickLivestreamMetadataPayload : KickWebhookPayload
{
    /// <summary>Gets the updated stream metadata.</summary>
    [JsonPropertyName("metadata")]
    public required KickStreamMetadata Metadata { get; init; }
}
