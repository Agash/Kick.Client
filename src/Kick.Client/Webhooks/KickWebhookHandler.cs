using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Agash.Webhook.Abstractions;
using Kick.Client.Serialization;
using Microsoft.Kiota.Abstractions;

namespace Kick.Client.Webhooks;

/// <summary>
/// Transport-neutral Kick webhook handler.
/// Verifies the RSA-PKCS1v15 SHA-256 signature and deserializes the payload
/// into a typed <see cref="KickWebhookEvent"/>.
/// </summary>
public sealed class KickWebhookHandler : IWebhookHandler<KickWebhookEvent>
{
    private readonly KickPublicKeyProvider _publicKeys;
    private readonly KickWebhookOptions _defaultOptions;

    /// <summary>Initializes a new instance of the <see cref="KickWebhookHandler"/> class.</summary>
    /// <param name="publicKeys">The key signatures are verified with.</param>
    /// <param name="defaultOptions">Validation options. Null uses the defaults.</param>
    public KickWebhookHandler(
        KickPublicKeyProvider publicKeys,
        KickWebhookOptions? defaultOptions = null
    )
    {
        ArgumentNullException.ThrowIfNull(publicKeys);
        _publicKeys = publicKeys;
        _defaultOptions = defaultOptions ?? new KickWebhookOptions();
    }

    /// <inheritdoc/>
    public Task<WebhookHandleResult<KickWebhookEvent>> HandleAsync(
        WebhookRequest request,
        CancellationToken cancellationToken = default
    ) => HandleAsync(request, _defaultOptions, cancellationToken);

    /// <summary>Handles the webhook with an explicit <paramref name="options"/> override.</summary>
    public async Task<WebhookHandleResult<KickWebhookEvent>> HandleAsync(
        WebhookRequest request,
        KickWebhookOptions options,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();

        string? messageId = request.GetFirstHeaderValue(KickWebhookHeaders.MessageId);
        string? timestamp = request.GetFirstHeaderValue(KickWebhookHeaders.MessageTimestamp);
        string? eventType = request.GetFirstHeaderValue(KickWebhookHeaders.EventType);
        if (
            string.IsNullOrEmpty(messageId)
            || string.IsNullOrEmpty(timestamp)
            || string.IsNullOrEmpty(eventType)
        )
        {
            return Rejected(400, "Missing required Kick-Event-* headers.");
        }

        if (
            !DateTimeOffset.TryParse(
                timestamp,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out DateTimeOffset sentAt
            )
        )
        {
            return Rejected(400, "Kick-Event-Message-Timestamp is not a date and time.");
        }

        if (options.RequireValidSignature)
        {
            string? signature = request.GetFirstHeaderValue(KickWebhookHeaders.Signature);
            if (string.IsNullOrEmpty(signature))
            {
                return Rejected(401, "Missing Kick-Event-Signature header.");
            }

            try
            {
                if (
                    !await VerifyAsync(
                            request.Body,
                            $"{messageId}.{timestamp}.",
                            signature,
                            options.PublicKeyPem,
                            cancellationToken
                        )
                        .ConfigureAwait(false)
                )
                {
                    return Rejected(401, "Kick-Event-Signature verification failed.");
                }
            }
            catch (Exception ex)
                when (ex
                        is HttpRequestException
                            or ApiException
                            or InvalidOperationException
                            or JsonException
                    || (
                        ex is OperationCanceledException
                        && !cancellationToken.IsCancellationRequested
                    )
                )
            {
                // Without the key the request is neither proven nor disproven; an error status lets Kick send it again.
                return Rejected(503, $"Kick's public key could not be read: {ex.Message}");
            }
        }

        IKickWebhookPayload? payload;
        try
        {
            payload = DeserializePayload(eventType, request.Body);
        }
        catch (JsonException ex)
        {
            return new WebhookHandleResult<KickWebhookEvent>
            {
                Response = WebhookResponse.Empty(200),
                IsAuthenticated = true,
                IsKnownEvent = true,
                FailureReason = $"The payload of '{eventType}' could not be read: {ex.Message}",
            };
        }

        return payload is null
            ? new WebhookHandleResult<KickWebhookEvent>
            {
                Response = WebhookResponse.Empty(200),
                IsAuthenticated = true,
                IsKnownEvent = false,
                FailureReason = $"The event type '{eventType}' is not known.",
            }
            : new WebhookHandleResult<KickWebhookEvent>
            {
                Response = WebhookResponse.Empty(200),
                IsAuthenticated = true,
                IsKnownEvent = true,
                Event = new KickWebhookEvent
                {
                    MessageId = messageId,
                    SubscriptionId = request.GetFirstHeaderValue(KickWebhookHeaders.SubscriptionId)
                        ?? string.Empty,
                    EventType = eventType,
                    EventVersion = request.GetFirstHeaderValue(KickWebhookHeaders.EventVersion)
                        ?? "1",
                    MessageTimestamp = sentAt,
                    RawBody = request.Body,
                    Payload = payload,
                },
            };
    }

    private static WebhookHandleResult<KickWebhookEvent> Rejected(int statusCode, string reason) =>
        new()
        {
            Response = WebhookResponse.PlainText(statusCode, reason),
            IsAuthenticated = false,
            IsKnownEvent = false,
            FailureReason = reason,
        };

    private async Task<bool> VerifyAsync(
        byte[] body,
        string prefix,
        string signatureHeader,
        string? fixedKey,
        CancellationToken ct
    )
    {
        byte[] signature = new byte[signatureHeader.Length];
        if (!Convert.TryFromBase64String(signatureHeader, signature, out int length))
        {
            return false;
        }

        // Signed content: "{messageId}.{timestamp}.{raw body}"
        byte[] signedContent = [.. Encoding.UTF8.GetBytes(prefix), .. body];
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

    private static IKickWebhookPayload? DeserializePayload(string eventType, byte[] body)
    {
        return eventType switch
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
            _ => null,
        };
    }
}
