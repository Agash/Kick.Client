using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kick.Client.Serialization;

/// <summary>Reads a duration given in seconds.</summary>
internal sealed class SecondsConverter : JsonConverter<TimeSpan>
{
    /// <inheritdoc/>
    public override TimeSpan Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => TimeSpan.FromSeconds(reader.GetInt32());

    /// <inheritdoc/>
    public override void Write(
        Utf8JsonWriter writer,
        TimeSpan value,
        JsonSerializerOptions options
    ) => writer.WriteNumberValue((long)value.TotalSeconds);
}
