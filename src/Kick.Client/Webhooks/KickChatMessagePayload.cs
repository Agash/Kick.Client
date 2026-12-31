using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.ChatMessageSent"/> event.</summary>
public sealed class KickChatMessagePayload : KickWebhookPayload
{
    /// <summary>Gets unique identifier for the chat message.</summary>
    [AllowNull]
    [JsonPropertyName("message_id")]
    public string MessageId
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets the user who sent the message.</summary>
    [JsonPropertyName("sender")]
    public required KickWebhookUser Sender { get; init; }

    /// <summary>Gets the plain-text content of the message.</summary>
    [AllowNull]
    [JsonPropertyName("content")]
    public string Content
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets emotes present in the message, with their character positions.</summary>
    [AllowNull]
    [JsonPropertyName("emotes")]
    public IReadOnlyList<KickEmote> Emotes
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets UTC timestamp when the message was created.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets information about the message this is a reply to, if applicable.</summary>
    [JsonPropertyName("replies_to")]
    public KickReplyInfo? RepliesTo { get; init; }
}
