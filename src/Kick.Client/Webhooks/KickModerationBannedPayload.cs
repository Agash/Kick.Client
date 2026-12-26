using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.ModerationBanned"/> event.</summary>
public sealed class KickModerationBannedPayload : IKickWebhookPayload
{
    /// <summary>Gets the channel broadcaster in whose channel the ban occurred.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets the moderator who issued the ban, if known.</summary>
    [JsonPropertyName("moderator")]
    public KickWebhookUser? Moderator { get; init; }

    /// <summary>Gets the user who was banned.</summary>
    [JsonPropertyName("banned_user")]
    public required KickWebhookUser BannedUser { get; init; }

    /// <summary>Gets details about the ban (reason, duration, expiry).</summary>
    [JsonPropertyName("metadata")]
    public required KickBanMetadata Metadata { get; init; }
}
