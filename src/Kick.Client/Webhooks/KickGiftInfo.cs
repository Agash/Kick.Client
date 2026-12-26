using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Details about a KICKs gift sent in a channel.</summary>
public sealed class KickGiftInfo
{
    /// <summary>Gets number of KICKs gifted.</summary>
    [JsonPropertyName("amount")]
    public int Amount { get; init; }

    /// <summary>Gets display name of the gift item.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets type identifier for the gift, if applicable.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Gets tier of the gift, if applicable.</summary>
    [JsonPropertyName("tier")]
    public string? Tier { get; init; }

    /// <summary>Gets optional message included with the gift.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    /// <summary>Gets duration in seconds that the gift is pinned in chat, if applicable.</summary>
    [JsonPropertyName("pinned_time_seconds")]
    public int? PinnedTimeSeconds { get; init; }
}
