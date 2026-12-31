using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Details about a KICKs gift sent in a channel.</summary>
public sealed class KickGiftInfo
{
    /// <summary>Gets number of KICKs gifted.</summary>
    [JsonPropertyName("amount")]
    public int Amount { get; init; }

    /// <summary>Gets display name of the gift item.</summary>
    [AllowNull]
    [JsonPropertyName("name")]
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets type identifier for the gift, if applicable.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Gets tier of the gift, if applicable.</summary>
    [JsonPropertyName("tier")]
    public string? Tier { get; init; }

    /// <summary>Gets optional message included with the gift.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    /// <summary>Gets how long the gift is pinned in chat, if it is.</summary>
    [JsonPropertyName("pinned_time_seconds")]
    public TimeSpan? PinnedTime { get; init; }
}
