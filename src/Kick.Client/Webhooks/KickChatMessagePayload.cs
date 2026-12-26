using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.ChatMessageSent"/> event.</summary>
public sealed class KickChatMessagePayload : IKickWebhookPayload
{
    /// <summary>Gets unique identifier for the chat message.</summary>
    [JsonPropertyName("message_id")]
    public string MessageId { get; init; } = string.Empty;

    /// <summary>Gets the channel broadcaster the message was sent in, if present.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }

    /// <summary>Gets the user who sent the message.</summary>
    [JsonPropertyName("sender")]
    public required KickWebhookUser Sender { get; init; }

    /// <summary>Gets the plain-text content of the message.</summary>
    [JsonPropertyName("content")]
    public string Content { get; init; } = string.Empty;

    /// <summary>Gets emotes present in the message, with their character positions.</summary>
    [JsonPropertyName("emotes")]
    public IReadOnlyList<KickEmote>? Emotes { get; init; }

    /// <summary>Gets UTC timestamp when the message was created.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets information about the message this is a reply to, if applicable.</summary>
    [JsonPropertyName("replies_to")]
    public KickReplyInfo? RepliesTo { get; init; }
}
