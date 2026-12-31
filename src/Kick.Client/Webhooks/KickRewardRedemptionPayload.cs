using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>Payload for a <see cref="KickEventTypes.RewardRedemptionUpdated"/> event.</summary>
public sealed class KickRewardRedemptionPayload : KickWebhookPayload
{
    /// <summary>Gets unique identifier for the redemption.</summary>
    [AllowNull]
    [JsonPropertyName("id")]
    public string Id
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets optional text input provided by the viewer when redeeming the reward.</summary>
    [JsonPropertyName("user_input")]
    public string? UserInput { get; init; }

    /// <summary>Gets how far the redemption is.</summary>
    [JsonPropertyName("status")]
    public KickRedemptionStatus Status { get; init; }

    /// <summary>Gets UTC timestamp when the reward was redeemed.</summary>
    [JsonPropertyName("redeemed_at")]
    public DateTimeOffset RedeemedAt { get; init; }

    /// <summary>Gets details of the reward that was redeemed.</summary>
    [JsonPropertyName("reward")]
    public required KickRewardInfo Reward { get; init; }

    /// <summary>Gets the viewer who redeemed the reward.</summary>
    [JsonPropertyName("redeemer")]
    public required KickWebhookUser Redeemer { get; init; }
}
