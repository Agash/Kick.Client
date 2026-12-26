using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Character start/end indices of an emote occurrence within a message string.</summary>
public sealed class KickEmotePosition
{
    /// <summary>Gets zero-based start character index of the emote token.</summary>
    [JsonPropertyName("s")]
    public int Start { get; init; }

    /// <summary>Gets zero-based index of the last character of the emote token (inclusive).</summary>
    [JsonPropertyName("e")]
    public int End { get; init; }
}
