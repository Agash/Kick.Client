using Kick.Client.Webhooks;

namespace Kick.Client;

/// <summary>A webhook subscription Kick holds for the app.</summary>
/// <param name="Id">The subscription's id.</param>
/// <param name="EventType">The event, one of <see cref="KickEventTypes"/>.</param>
/// <param name="Version">The event's version.</param>
/// <param name="BroadcasterUserId">The channel.</param>
public sealed record KickEventSubscription(
    string Id,
    string EventType,
    int Version,
    long? BroadcasterUserId
);
