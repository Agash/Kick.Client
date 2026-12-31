using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Agash.Webhook.Abstractions;
using Kick.Client.Serialization;
using Microsoft.Kiota.Abstractions;

namespace Kick.Client.Webhooks;

/// <summary>
/// Reads Kick's webhook deliveries: checks the RSA signature with the key Kick publishes and turns the payload into a
/// typed event. One instance serves every channel.
/// </summary>
/// <param name="publicKeys">The key signatures are verified with.</param>
public sealed class KickWebhookHandler(KickPublicKeyProvider publicKeys)
    : WebhookHandler<KickWebhookEvent, KickWebhookOptions>
{
    // A repeated key fails: another reader of the same signed body could take the other value.
    private static readonly JsonDocumentOptions _strict = new()
    {
        AllowDuplicateProperties = false,
    };

    private readonly KickPublicKeyProvider _publicKeys = publicKeys
        ?? throw new ArgumentNullException(nameof(publicKeys));

    /// <inheritdoc/>
    protected override async Task<WebhookHandleResult<KickWebhookEvent>> HandleDeliveryAsync(
        WebhookRequest request,
        KickWebhookOptions options,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(options);
        string? messageId = request.GetFirstHeaderValue(KickWebhookHeaders.MessageId);
        string? timestamp = request.GetFirstHeaderValue(KickWebhookHeaders.MessageTimestamp);
        string? eventType = request.GetFirstHeaderValue(KickWebhookHeaders.EventType);
        if (
            string.IsNullOrEmpty(messageId)
            || string.IsNullOrEmpty(eventType)
            || !DateTimeOffset.TryParse(
                timestamp,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out DateTimeOffset sentAt
            )
        )
        {
            return Rejected(
                HttpStatusCode.BadRequest,
                "A Kick-Event-* header is missing or cannot be read."
            );
        }

        if (!options.RequireValidSignature)
        {
            return Read(request, messageId, sentAt, eventType) with { IsAuthenticated = false };
        }

        try
        {
            return await VerifyAsync(
                    request,
                    $"{messageId}.{timestamp}.",
                    options.PublicKeyPem,
                    cancellationToken
                )
                .ConfigureAwait(false)
                ? Read(request, messageId, sentAt, eventType)
                : Rejected(
                    HttpStatusCode.Unauthorized,
                    $"The signature in '{KickWebhookHeaders.Signature}' is missing or does not match."
                );
        }
        catch (Exception ex)
            when (ex
                    is HttpRequestException
                        or ApiException
                        or InvalidOperationException
                        or JsonException
                || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            )
        {
            // Without the key the request is neither proven nor disproven; an error status lets Kick send it again.
            return Rejected(
                HttpStatusCode.ServiceUnavailable,
                $"Kick's public key could not be read: {ex.Message}"
            );
        }
    }

    private static WebhookHandleResult<KickWebhookEvent> Rejected(
        HttpStatusCode status,
        string reason
    ) => WebhookHandleResult.Rejected<KickWebhookEvent>((int)status, reason);

    // Kick ends a subscription whose endpoint keeps failing, so an event this library cannot read is accepted.
    private static WebhookHandleResult<KickWebhookEvent> Read(
        WebhookRequest request,
        string messageId,
        DateTimeOffset sentAt,
        string eventType
    )
    {
        try
        {
            KickWebhookPayload payload = PayloadOf(eventType, request.Body.Span)
                ?? throw new JsonException("It is null.");
            return WebhookHandleResult.Accepted(
                new KickWebhookEvent
                {
                    MessageId = messageId,
                    SubscriptionId = request.GetFirstHeaderValue(KickWebhookHeaders.SubscriptionId),
                    EventType = eventType,
                    EventVersion = VersionOf(request),
                    MessageTimestamp = sentAt,
                    RawBody = request.Body,
                    Payload = payload,
                },
                isKnownEvent: payload is not KickUnknownPayload
            );
        }
        catch (JsonException ex)
        {
            return WebhookHandleResult.Unread<KickWebhookEvent>(
                $"The payload of '{eventType}' could not be read: {ex.Message}",
                isKnownEvent: KickEventTypes.All.Contains(eventType, StringComparer.Ordinal),
                (int)HttpStatusCode.OK
            );
        }
    }

    private static KickWebhookPayload? PayloadOf(string eventType, ReadOnlySpan<byte> body) =>
        eventType switch
        {
            KickEventTypes.ChatMessageSent => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickChatMessagePayload
            ),
            KickEventTypes.ChannelFollowed => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickChannelFollowedPayload
            ),
            KickEventTypes.SubscriptionNew or KickEventTypes.SubscriptionRenewal =>
                JsonSerializer.Deserialize(body, KickJsonContext.Default.KickSubscriptionPayload),
            KickEventTypes.SubscriptionGifts => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickSubscriptionGiftsPayload
            ),
            KickEventTypes.RewardRedemptionUpdated => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickRewardRedemptionPayload
            ),
            KickEventTypes.LivestreamStatusUpdated => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickLivestreamStatusPayload
            ),
            KickEventTypes.LivestreamMetadataUpdated => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickLivestreamMetadataPayload
            ),
            KickEventTypes.ModerationBanned => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickModerationBannedPayload
            ),
            KickEventTypes.KicksGifted => JsonSerializer.Deserialize(
                body,
                KickJsonContext.Default.KickKicksGiftedPayload
            ),
            _ => UnknownPayloadOf(body),
        };

    private static KickUnknownPayload UnknownPayloadOf(ReadOnlySpan<byte> body)
    {
        var data = JsonElement.Parse(body, _strict);
        return new KickUnknownPayload { Data = data, Broadcaster = BroadcasterOf(data) };
    }

    // Every documented event has a broadcaster. One of another shape is still in the data.
    private static KickWebhookUser? BroadcasterOf(JsonElement data)
    {
        if (
            data.ValueKind != JsonValueKind.Object
            || !data.TryGetProperty("broadcaster", out JsonElement broadcaster)
        )
        {
            return null;
        }

        try
        {
            return broadcaster.Deserialize(KickJsonContext.Default.KickWebhookUser);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static int? VersionOf(WebhookRequest request) =>
        int.TryParse(
            request.GetFirstHeaderValue(KickWebhookHeaders.EventVersion),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out int version
        )
            ? version
            : null;

    private static bool Verify(byte[] signedContent, byte[] signature, string publicKeyPem)
    {
        using var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(publicKeyPem);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException("The public key is not a PEM key.", ex);
        }

        return rsa.VerifyData(
            signedContent,
            signature,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1
        );
    }

    private async Task<bool> VerifyAsync(
        WebhookRequest request,
        string prefix,
        string? fixedKey,
        CancellationToken ct
    )
    {
        string encoded = request.GetFirstHeaderValue(KickWebhookHeaders.Signature) ?? string.Empty;
        byte[] signature = new byte[encoded.Length];
        if (!Convert.TryFromBase64String(encoded, signature, out int length) || length == 0)
        {
            return false;
        }

        // Signed content: "{messageId}.{timestamp}.{raw body}"
        byte[] signedContent = [.. Encoding.UTF8.GetBytes(prefix), .. request.Body.Span];
        signature = signature[..length];
        if (fixedKey is not null)
        {
            return Verify(signedContent, signature, fixedKey);
        }

        string key = await _publicKeys.GetAsync(ct).ConfigureAwait(false);
        if (Verify(signedContent, signature, key))
        {
            return true;
        }

        string current = await _publicKeys.GetAfterAsync(key, ct).ConfigureAwait(false);
        return !string.Equals(current, key, StringComparison.Ordinal)
            && Verify(signedContent, signature, current);
    }
}
