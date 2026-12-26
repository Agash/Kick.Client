using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>A single chat badge displayed beside a user's name.</summary>
public sealed class KickBadge
{
    /// <summary>Gets human-readable label for the badge (e.g. <c>Moderator</c>).</summary>
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    /// <summary>Gets machine-readable badge type identifier (e.g. <c>moderator</c>).</summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>Gets optional numeric count associated with the badge (e.g. months subscribed).</summary>
    [JsonPropertyName("count")]
    public int? Count { get; init; }
}
