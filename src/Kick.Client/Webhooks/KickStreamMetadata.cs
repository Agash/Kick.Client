using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Metadata describing a Kick livestream (title, language, category, etc.).</summary>
public sealed class KickStreamMetadata
{
    /// <summary>Gets stream title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>Gets language code for the stream (e.g. <c>en</c>).</summary>
    [JsonPropertyName("language")]
    public string? Language { get; init; }

    /// <summary>Gets whether the stream is flagged as containing mature content.</summary>
    [JsonPropertyName("has_mature_content")]
    public bool? HasMatureContent { get; init; }

    /// <summary>Gets stream category/game.</summary>
    [JsonPropertyName("category")]
    public KickStreamCategory? Category { get; init; }
}
