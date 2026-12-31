using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>A single chat badge displayed beside a user's name.</summary>
public sealed class KickBadge
{
    /// <summary>Gets human-readable label for the badge (e.g. <c>Moderator</c>).</summary>
    [AllowNull]
    [JsonPropertyName("text")]
    public string Text
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets machine-readable badge type identifier (e.g. <c>moderator</c>).</summary>
    [AllowNull]
    [JsonPropertyName("type")]
    public string Type
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets optional numeric count associated with the badge (e.g. months subscribed).</summary>
    [JsonPropertyName("count")]
    public int? Count { get; init; }
}
