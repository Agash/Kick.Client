namespace Kick.Client.Webhooks;

/// <summary>How far a reward redemption is.</summary>
public enum KickRedemptionStatus
{
    /// <summary>A value this version does not know.</summary>
    Unknown,

    /// <summary>It waits for the channel to accept or reject it.</summary>
    Pending,

    /// <summary>The channel accepted it, or the reward skips the queue.</summary>
    Accepted,

    /// <summary>The channel rejected it, and the viewer has the points back.</summary>
    Rejected,
}
