using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PZ.FFmpegTool.Common;

internal class AvaColorConverter : JsonConverter<Avalonia.Media.Color>
{
    public override Avalonia.Media.Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetUInt32(out var d))
        {
            return Avalonia.Media.Color.FromUInt32(d);
        }
        throw new JsonException("Invalid avalonia color value.");
    }

    public override void Write(Utf8JsonWriter writer, Avalonia.Media.Color value, JsonSerializerOptions options)
    {
        var uintValue = value.ToUInt32();
        writer.WriteNumberValue(uintValue);
    }
}

internal class GuidConverter : JsonConverter<Guid>
{
    public override Guid Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && Guid.TryParse(reader.GetString(), out var v))
        {
            return v;
        }
        throw new JsonException("Invalid guid value.");
    }

    public override void Write(Utf8JsonWriter writer, Guid value, JsonSerializerOptions options)
    {
        var str = value.ToString();
        writer.WriteStringValue(str);
    }
}