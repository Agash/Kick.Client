using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Details about a ban or timeout action.</summary>
public sealed class KickBanMetadata
{
    /// <summary>Gets reason provided for the ban, if any.</summary>
    [JsonPropertyName("reason")]
    public string? Reason { get; init; }

    /// <summary>Gets UTC timestamp when the ban was created.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>Gets UTC timestamp when the ban expires (permanent ban if <see langword="null"/>).</summary>
    [JsonPropertyName("expires_at")]
    public DateTimeOffset? ExpiresAt { get; init; }
}
