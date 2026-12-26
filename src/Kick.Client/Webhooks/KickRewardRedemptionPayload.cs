using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.RewardRedemptionUpdated"/> event.</summary>
public sealed class KickRewardRedemptionPayload : IKickWebhookPayload
{
    /// <summary>Gets unique identifier for the redemption.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>Gets optional text input provided by the viewer when redeeming the reward.</summary>
    [JsonPropertyName("user_input")]
    public string? UserInput { get; init; }

    /// <summary>Gets current status of the redemption (<c>pending</c>, <c>accepted</c> or <c>rejected</c>).</summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>Gets UTC timestamp when the reward was redeemed.</summary>
    [JsonPropertyName("redeemed_at")]
    public DateTimeOffset RedeemedAt { get; init; }

    /// <summary>Gets details of the reward that was redeemed.</summary>
    [JsonPropertyName("reward")]
    public required KickRewardInfo Reward { get; init; }

    /// <summary>Gets the viewer who redeemed the reward.</summary>
    [JsonPropertyName("redeemer")]
    public required KickWebhookUser Redeemer { get; init; }

    /// <summary>Gets the channel broadcaster whose reward was redeemed.</summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }
}
