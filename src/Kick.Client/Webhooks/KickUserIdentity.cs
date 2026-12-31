using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Chat identity information for a user (username colour and chat badges).</summary>
public sealed class KickUserIdentity
{
    /// <summary>Gets the hex colour code for the user's username in chat, if set.</summary>
    [JsonPropertyName("username_color")]
    public string? UsernameColor { get; init; }

    /// <summary>Gets the list of chat badges currently displayed for the user.</summary>
    [AllowNull]
    [JsonPropertyName("badges")]
    public IReadOnlyList<KickBadge> Badges
    {
        get => field ?? [];
        init;
    }
}
