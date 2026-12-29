using System.Text.Json.Serialization;

namespace Kick.Client.Webhooks;

/// <summary>
/// What an event says. The types derived from it are all there are, so a <see langword="switch"/> over them needs no default case.
/// </summary>
public closed class KickWebhookPayload
{
    /// <summary>
    /// Gets the channel it happened on. An app has one webhook URL, so with several channels this tells whose event it is.
    /// </summary>
    [JsonPropertyName("broadcaster")]
    public KickWebhookUser? Broadcaster { get; init; }
}
