namespace Kick.Client.Webhooks;

/// <summary>String constants for every Kick webhook event type.</summary>
public static class KickEventTypes
{
    /// <summary>Fired when a chat message is sent in a channel (<c>chat.message.sent</c>).</summary>
    public const string ChatMessageSent = "chat.message.sent";

    /// <summary>Fired when a user follows a channel (<c>channel.followed</c>).</summary>
    public const string ChannelFollowed = "channel.followed";

    /// <summary>Fired when a user renews an existing subscription (<c>channel.subscription.renewal</c>).</summary>
    public const string SubscriptionRenewal = "channel.subscription.renewal";

    /// <summary>Fired when subscription gifts are sent to the channel (<c>channel.subscription.gifts</c>).</summary>
    public const string SubscriptionGifts = "channel.subscription.gifts";

    /// <summary>Fired when a user starts a new subscription (<c>channel.subscription.new</c>).</summary>
    public const string SubscriptionNew = "channel.subscription.new";

    /// <summary>Fired when a channel-points reward redemption is updated (<c>channel.reward.redemption.updated</c>).</summary>
    public const string RewardRedemptionUpdated = "channel.reward.redemption.updated";

    /// <summary>Fired when the livestream goes live or ends (<c>livestream.status.updated</c>).</summary>
    public const string LivestreamStatusUpdated = "livestream.status.updated";

    /// <summary>Fired when livestream metadata (title, category, etc.) changes (<c>livestream.metadata.updated</c>).</summary>
    public const string LivestreamMetadataUpdated = "livestream.metadata.updated";

    /// <summary>Fired when a user is banned or timed out in a channel (<c>moderation.banned</c>).</summary>
    public const string ModerationBanned = "moderation.banned";

    /// <summary>Fired when KICKs (platform currency) are gifted in a channel (<c>kicks.gifted</c>).</summary>
    public const string KicksGifted = "kicks.gifted";

    /// <summary>Gets every event type, for subscribing to all of them.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        ChatMessageSent,
        ChannelFollowed,
        SubscriptionNew,
        SubscriptionRenewal,
        SubscriptionGifts,
        RewardRedemptionUpdated,
        LivestreamStatusUpdated,
        LivestreamMetadataUpdated,
        ModerationBanned,
        KicksGifted,
    ];
}
