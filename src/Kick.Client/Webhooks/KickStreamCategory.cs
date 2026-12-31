using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>A Kick stream category (game or content category).</summary>
public sealed class KickStreamCategory
{
    /// <summary>Gets unique numeric identifier of the category.</summary>
    [JsonPropertyName("id")]
    public long Id { get; init; }

    /// <summary>Gets display name of the category.</summary>
    [AllowNull]
    [JsonPropertyName("name")]
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets URL of the category thumbnail image, if available.</summary>
    [JsonPropertyName("thumbnail")]
    public Uri? Thumbnail { get; init; }
}
