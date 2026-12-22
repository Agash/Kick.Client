using Kick.Client.Generated;
using Kick.Client.Generated.Models.Endpoints;
using Kick.Client.Webhooks;

namespace Kick.Client;

/// <summary>
/// Manages the app's webhook event subscriptions. Kick delivers the events to the webhook URL set in the app's
/// settings on kick.com; a subscription cannot name another address.
/// </summary>
/// <remarks>
/// Kick keeps subscriptions until they are deleted, and drops one whose endpoint fails for more than a day. Call
/// <see cref="EnsureSubscribedAsync"/> at each start.
/// </remarks>
/// <param name="api">The API client, signed in with the <c>events:subscribe</c> scope or an app access token.</param>
public sealed class KickSubscriptionClient(KickApiClient api)
{
    private const int EventVersion = 1;

    private readonly KickApiClient _api = api ?? throw new ArgumentNullException(nameof(api));

    /// <summary>Lists the app's subscriptions.</summary>
    /// <param name="broadcasterUserId">Only this channel's; null lists every one the token may see.</param>
    /// <param name="ct">Cancels the request.</param>
    public async Task<IReadOnlyList<KickEventSubscription>> GetAsync(
        long? broadcasterUserId = null,
        CancellationToken ct = default
    )
    {
        var response = await _api
            .Public.V1.Events.Subscriptions.GetAsSubscriptionsGetResponseAsync(
                request => request.QueryParameters.BroadcasterUserId = broadcasterUserId,
                ct
            )
            .ConfigureAwait(false);

        return
        [
            .. (response?.Data ?? [])
                .Where(static subscription => subscription is { Id: not null, Event: not null })
                .Select(static subscription => new KickEventSubscription(
                    subscription.Id!,
                    subscription.Event!,
                    subscription.Version ?? EventVersion,
                    subscription.BroadcasterUserId
                )),
        ];
    }

    /// <summary>Subscribes to events. Kick answers for each event, so some can fail while others succeed.</summary>
    /// <param name="eventTypes">The events, from <see cref="KickEventTypes"/>.</param>
    /// <param name="broadcasterUserId">
    /// The channel. Required with an app access token; with a user access token Kick uses the signed-in user's channel.
    /// </param>
    /// <param name="ct">Cancels the request.</param>
    public async Task<IReadOnlyList<KickSubscriptionResult>> SubscribeAsync(
        IReadOnlyCollection<string> eventTypes,
        int? broadcasterUserId = null,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(eventTypes);
        if (eventTypes.Count == 0)
        {
            return [];
        }

        var response = await _api
            .Public.V1.Events.Subscriptions.PostAsSubscriptionsPostResponseAsync(
                new PostEventsSubscriptionsParams
                {
                    BroadcasterUserId = broadcasterUserId,
                    Events =
                    [
                        .. eventTypes.Select(static type => new Event
                        {
                            Name = type,
                            Version = EventVersion,
                        }),
                    ],
                    Method = PostEventsSubscriptionsParams_method.Webhook,
                },
                cancellationToken: ct
            )
            .ConfigureAwait(false);

        Dictionary<string, PostEventSubscription> answers = new(StringComparer.Ordinal);
        foreach (PostEventSubscription answer in response?.Data ?? [])
        {
            if (answer.Name is not null)
            {
                answers[answer.Name] = answer;
            }
        }

        return
        [
            .. eventTypes.Select(type =>
                answers.TryGetValue(type, out PostEventSubscription? answer)
                    ? new KickSubscriptionResult(
                        type,
                        answer.SubscriptionId,
                        string.IsNullOrEmpty(answer.Error) ? null : answer.Error
                    )
                    : new KickSubscriptionResult(type, null, "Kick did not answer for this event.")
            ),
        ];
    }

    /// <summary>Subscribes to those of the events the channel has no subscription for yet.</summary>
    /// <param name="eventTypes">The events, from <see cref="KickEventTypes"/>.</param>
    /// <param name="broadcasterUserId">The channel.</param>
    /// <param name="ct">Cancels the requests.</param>
    /// <returns>One result for each event, those that were already subscribed included.</returns>
    public async Task<IReadOnlyList<KickSubscriptionResult>> EnsureSubscribedAsync(
        IReadOnlyCollection<string> eventTypes,
        int broadcasterUserId,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(eventTypes);
        IReadOnlyList<KickEventSubscription> existing = await GetAsync(broadcasterUserId, ct)
            .ConfigureAwait(false);
        Dictionary<string, string> ids = new(StringComparer.Ordinal);
        foreach (
            KickEventSubscription subscription in existing.Where(s => s.Version == EventVersion)
        )
        {
            ids[subscription.EventType] = subscription.Id;
        }

        IReadOnlyList<KickSubscriptionResult> added = await SubscribeAsync(
                [.. eventTypes.Where(type => !ids.ContainsKey(type))],
                broadcasterUserId,
                ct
            )
            .ConfigureAwait(false);

        return
        [
            .. eventTypes
                .Where(ids.ContainsKey)
                .Select(type => new KickSubscriptionResult(type, ids[type], null)),
            .. added,
        ];
    }

    /// <summary>Deletes subscriptions.</summary>
    /// <param name="subscriptionIds">The subscriptions' ids.</param>
    /// <param name="ct">Cancels the request.</param>
    public async Task UnsubscribeAsync(
        IReadOnlyCollection<string> subscriptionIds,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(subscriptionIds);
        if (subscriptionIds.Count == 0)
        {
            return;
        }

        await _api
            .Public.V1.Events.Subscriptions.DeleteAsync(
                request => request.QueryParameters.Id = [.. subscriptionIds],
                ct
            )
            .ConfigureAwait(false);
    }
}

/// <summary>A webhook subscription Kick holds for the app.</summary>
/// <param name="Id">The subscription's id.</param>
/// <param name="EventType">The event, one of <see cref="KickEventTypes"/>.</param>
/// <param name="Version">The event's version.</param>
/// <param name="BroadcasterUserId">The channel.</param>
public sealed record KickEventSubscription(
    string Id,
    string EventType,
    int Version,
    int? BroadcasterUserId
);

/// <summary>What Kick answered for one event of a subscription request.</summary>
/// <param name="EventType">The event.</param>
/// <param name="SubscriptionId">The subscription's id, when there is one.</param>
/// <param name="Error">Why Kick refused it, or null when it is subscribed.</param>
public sealed record KickSubscriptionResult(string EventType, string? SubscriptionId, string? Error)
{
    /// <summary>Whether the event is subscribed.</summary>
    public bool IsSuccess => Error is null;
}
