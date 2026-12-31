using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>An emote used within a chat message.</summary>
public sealed class KickEmote
{
    /// <summary>Gets the unique identifier of the emote.</summary>
    [AllowNull]
    [JsonPropertyName("emote_id")]
    public string EmoteId
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets character positions within the message text where the emote appears.</summary>
    [AllowNull]
    [JsonPropertyName("positions")]
    public IReadOnlyList<KickEmotePosition> Positions
    {
        get => field ?? [];
        init;
    }
}
