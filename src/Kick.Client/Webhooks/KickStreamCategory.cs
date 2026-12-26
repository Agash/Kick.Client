using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>A Kick stream category (game or content category).</summary>
public sealed class KickStreamCategory
{
    /// <summary>Gets unique numeric identifier of the category.</summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>Gets display name of the category.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets URL of the category thumbnail image, if available.</summary>
    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; init; }
}
