using System.Text.Json.Serialization;

namespace Kick.Client.Authentication;

/// <summary>The introspection endpoint's answer.</summary>
/// <param name="Data">What it says about the token.</param>
internal sealed record KickTokenInfoResponse(
    [property: JsonPropertyName("data")] KickTokenInfoAnswer? Data = null
);
