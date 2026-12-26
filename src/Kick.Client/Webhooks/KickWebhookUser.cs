using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>A Kick user/broadcaster object as it appears in webhook payloads.</summary>
public sealed class KickWebhookUser
{
    /// <summary>Gets whether the user sent the action anonymously.</summary>
    [JsonPropertyName("is_anonymous")]
    public bool? IsAnonymous { get; init; }

    /// <summary>Gets the user's numeric Kick user ID.</summary>
    [JsonPropertyName("user_id")]
    public long? UserId { get; init; }

    /// <summary>Gets the user's Kick username.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; init; }

    /// <summary>Gets whether the user's account has been verified by Kick.</summary>
    [JsonPropertyName("is_verified")]
    public bool? IsVerified { get; init; }

    /// <summary>Gets URL of the user's profile picture.</summary>
    [JsonPropertyName("profile_picture")]
    public string? ProfilePicture { get; init; }

    /// <summary>Gets the URL slug for the user's channel (e.g. <c>my_channel</c>).</summary>
    [JsonPropertyName("channel_slug")]
    public string? ChannelSlug { get; init; }

    /// <summary>Gets chat identity information including colour and badges.</summary>
    [JsonPropertyName("identity")]
    public KickUserIdentity? Identity { get; init; }
}
