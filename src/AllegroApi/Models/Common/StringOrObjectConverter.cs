using System.Text.Json;
using System.Text.Json.Serialization;

namespace AllegroApi.Models.Common;

/// <summary>Reads older string values as well as the current structured field.</summary>
internal abstract class StringOrObjectConverter<T> : JsonConverter<T> where T : class
{
    protected abstract T FromString(string value);

    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String
            ? FromString(reader.GetString()!)
            : JsonSerializer.Deserialize<T>(ref reader, options);

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}
