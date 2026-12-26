namespace Kick.Client;

/// <summary>What Kick answered for one event of a subscription request.</summary>
/// <param name="EventType">The event.</param>
/// <param name="SubscriptionId">The subscription's id, when there is one.</param>
/// <param name="Error">Why Kick refused it, or null when it is subscribed.</param>
public sealed record KickSubscriptionResult(string EventType, string? SubscriptionId, string? Error)
{
    /// <summary>Gets a value indicating whether the event is subscribed.</summary>
    public bool IsSuccess => Error is null;
}
