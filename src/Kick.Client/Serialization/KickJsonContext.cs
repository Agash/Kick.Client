using System.Text.Json.Serialization;
using Kick.Client.Authentication;
using Kick.Client.Webhooks;

namespace Kick.Client.Serialization;

/// <summary>How tokens and webhook payloads are read, without reflection.</summary>
// A repeated key fails: another reader of the same signed body could take the other value.
[JsonSourceGenerationOptions(
    AllowDuplicateProperties = false,
    Converters = [
        typeof(AddressConverter),
        typeof(LenientEnumConverter<KickRedemptionStatus>),
        typeof(LenientEnumConverter<KickTokenType>),
        typeof(SecondsConverter),
    ],
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(KickTokenInfoResponse))]
[JsonSerializable(typeof(KickTokenAnswer))]
[JsonSerializable(typeof(KickWebhookUser))]
[JsonSerializable(typeof(KickChatMessagePayload))]
[JsonSerializable(typeof(KickChannelFollowedPayload))]
[JsonSerializable(typeof(KickSubscriptionPayload))]
[JsonSerializable(typeof(KickSubscriptionGiftsPayload))]
[JsonSerializable(typeof(KickRewardRedemptionPayload))]
[JsonSerializable(typeof(KickLivestreamStatusPayload))]
[JsonSerializable(typeof(KickLivestreamMetadataPayload))]
[JsonSerializable(typeof(KickModerationBannedPayload))]
[JsonSerializable(typeof(KickKicksGiftedPayload))]
internal sealed partial class KickJsonContext : JsonSerializerContext;
