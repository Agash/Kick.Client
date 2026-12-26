using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Identifies the original message that a chat reply is directed at.</summary>
public sealed class KickReplyInfo
{
    /// <summary>Gets unique identifier of the original message being replied to.</summary>
    [JsonPropertyName("message_id")]
    public string MessageId { get; init; } = string.Empty;

    /// <summary>Gets content of the original message, if provided.</summary>
    [JsonPropertyName("content")]
    public string? Content { get; init; }

    /// <summary>Gets the user who sent the original message.</summary>
    [JsonPropertyName("sender")]
    public KickWebhookUser? Sender { get; init; }
}
