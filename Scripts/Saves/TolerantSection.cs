using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MathRacer.Saves;

/// <summary>
/// Reads a section of the save that must never stop the rest of it from loading, as the second car of the split screen:
/// a value that is not such a section at all (a number, a text, a field of the wrong kind inside) is read as null, which
/// <c>SaveMigrations.Repair</c> mends to the defaults. It is written as any section is.
/// </summary>
internal sealed class TolerantSection<T> : JsonConverter<T>
    where T : class
{
    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            return null;
        try
        {
            return document.RootElement.Deserialize<T>(options);
        }
        catch (Exception error) when (error is JsonException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}
