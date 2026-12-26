using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Summary information about a channel-points reward.</summary>
public sealed class KickRewardInfo
{
    /// <summary>Gets unique identifier of the reward.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>Gets display title of the reward.</summary>
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    /// <summary>Gets cost of the reward in channel points.</summary>
    [JsonPropertyName("cost")]
    public int Cost { get; init; }

    /// <summary>Gets optional description of the reward.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }
}
