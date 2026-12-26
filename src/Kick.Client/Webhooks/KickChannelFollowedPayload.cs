using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.ChannelFollowed"/> event.</summary>
public sealed class KickChannelFollowedPayload : IKickWebhookPayload
{
    /// <summary>Gets the channel that was followed.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets the user who followed the channel.</summary>
    [JsonPropertyName("follower")]
    public required KickWebhookUser Follower { get; init; }
}
