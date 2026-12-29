using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kick.Client.Serialization;

/// <summary>
/// Reads the names of an enum, whatever their case and however their words are separated. A name it does not have,
/// which Kick may add at any time, becomes the first value, <c>Unknown</c>.
/// </summary>
/// <typeparam name="TEnum">The enum.</typeparam>
internal sealed class LenientEnumConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    /// <inheritdoc/>
    public override TEnum Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        string name = (reader.GetString() ?? string.Empty)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal);
        return
            Enum.TryParse(name, ignoreCase: true, out TEnum value)
            && string.Equals(Enum.GetName(value), name, StringComparison.OrdinalIgnoreCase)
            ? value
            : default;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()));
}
