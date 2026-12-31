using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Summary information about a channel-points reward.</summary>
public sealed class KickRewardInfo
{
    /// <summary>Gets unique identifier of the reward.</summary>
    [AllowNull]
    [JsonPropertyName("id")]
    public string Id
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets display title of the reward.</summary>
    [AllowNull]
    [JsonPropertyName("title")]
    public string Title
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets cost of the reward in channel points.</summary>
    [JsonPropertyName("cost")]
    public int Cost { get; init; }

    /// <summary>Gets optional description of the reward.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }
}
