using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.LivestreamStatusUpdated"/> event.</summary>
public sealed class KickLivestreamStatusPayload : IKickWebhookPayload
{
    /// <summary>Gets the broadcaster whose livestream status changed.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets a value indicating whether the stream is currently live; <see langword="false"/> if it has ended.</summary>
    [JsonPropertyName("is_live")]
    public bool IsLive { get; init; }

    /// <summary>Gets title of the livestream at the time of the status change, if available.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>Gets UTC timestamp when the stream started, if it is live.</summary>
    [JsonPropertyName("started_at")]
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>Gets UTC timestamp when the stream ended, if it has finished.</summary>
    [JsonPropertyName("ended_at")]
    public DateTimeOffset? EndedAt { get; init; }
}
