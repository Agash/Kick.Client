using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>An emote used within a chat message.</summary>
public sealed class KickEmote
{
    /// <summary>Gets the unique identifier of the emote.</summary>
    [JsonPropertyName("emote_id")]
    public string EmoteId { get; init; } = string.Empty;

    /// <summary>Gets character positions within the message text where the emote appears.</summary>
    [JsonPropertyName("positions")]
    public IReadOnlyList<KickEmotePosition>? Positions { get; init; }
}
