namespace Kick.Client.Webhooks;

/// <summary>What every event carries: the channel it happened on.</summary>
public interface IKickWebhookPayload
{
    /// <summary>
    /// Gets the channel. An app has one webhook URL, so with several channels this tells whose event it is.
    /// </summary>
    KickWebhookUser? Broadcaster { get; }
}
