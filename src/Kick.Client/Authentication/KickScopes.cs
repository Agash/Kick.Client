namespace Kick.Client.Authentication;

/// <summary>
/// What an app may ask a user for, and the combinations common apps need. Add to one with
/// <c>[.. KickScopes.ChatBot, KickScopes.KicksRead]</c>.
/// </summary>
public static class KickScopes
{
    /// <summary>View user information (username, streamer ID, etc.).</summary>
    public const string UserRead = "user:read";

    /// <summary>View channel information (description, category, etc.).</summary>
    public const string ChannelRead = "channel:read";

    /// <summary>Update livestream metadata (title, category, etc.).</summary>
    public const string ChannelWrite = "channel:write";

    /// <summary>Read channel points rewards.</summary>
    public const string ChannelRewardsRead = "channel:rewards:read";

    /// <summary>Read, add, edit and delete channel points rewards.</summary>
    public const string ChannelRewardsWrite = "channel:rewards:write";

    /// <summary>Send chat messages / operate chat bots.</summary>
    public const string ChatWrite = "chat:write";

    /// <summary>Read the stream URL and stream key.</summary>
    public const string StreamKeyRead = "streamkey:read";

    /// <summary>Subscribe to all channel events (chat, follows, subscriptions, etc.).</summary>
    public const string EventsSubscribe = "events:subscribe";

    /// <summary>Execute ban and unban actions on users.</summary>
    public const string ModerationBan = "moderation:ban";

    /// <summary>Execute moderation actions on chat messages (delete, pin, etc.).</summary>
    public const string ModerationChatMessageManage = "moderation:chat_message:manage";

    /// <summary>View KICKs-related information (leaderboards, etc.).</summary>
    public const string KicksRead = "kicks:read";

    /// <summary>View the ads settings and ad breaks of a channel.</summary>
    public const string AdsRead = "ads:read";

    /// <summary>Manage the ads settings and ad breaks of a channel.</summary>
    public const string AdsWrite = "ads:write";

    /// <summary>
    /// Gets scopes required for a chat bot integration:
    /// <c>user:read channel:read chat:write events:subscribe</c>.
    /// </summary>
    public static IReadOnlyList<string> ChatBot { get; } =
    [UserRead, ChannelRead, ChatWrite, EventsSubscribe];

    /// <summary>
    /// Gets scopes for a full webhook-based provider (events, metadata, reward management, moderation):
    /// <c>user:read channel:read channel:write channel:rewards:read channel:rewards:write events:subscribe moderation:ban kicks:read</c>.
    /// </summary>
    public static IReadOnlyList<string> WebhookProvider { get; } =
    [
        UserRead,
        ChannelRead,
        ChannelWrite,
        ChannelRewardsRead,
        ChannelRewardsWrite,
        EventsSubscribe,
        ModerationBan,
        KicksRead,
    ];

    /// <summary>
    /// Gets read-only scopes that grant no write or moderation access:
    /// <c>user:read channel:read channel:rewards:read kicks:read</c>.
    /// </summary>
    public static IReadOnlyList<string> ReadOnly { get; } =
    [UserRead, ChannelRead, ChannelRewardsRead, KicksRead];
}
