using System.Text.Json;

namespace Kick.Client.Webhooks;

/// <summary>
/// The payload of an event type this version does not know. <see cref="KickWebhookEvent.EventType"/> has its name.
/// </summary>
public sealed class KickUnknownPayload : KickWebhookPayload
{
    /// <summary>Gets everything Kick sent.</summary>
    public required JsonElement Data { get; init; }
}
