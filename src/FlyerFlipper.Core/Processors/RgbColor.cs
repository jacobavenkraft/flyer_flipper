using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Processors;

/// <summary>An opaque sRGB colour, saved as <c>"#RRGGBB"</c>.</summary>
[JsonConverter(typeof(RgbColorJsonConverter))]
public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public override string ToString() => $"#{R:X2}{G:X2}{B:X2}";

    public static bool TryParse(string? text, out RgbColor color)
    {
        color = default;
        if (text is not { Length: 7 } || text[0] != '#'
            || !int.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        color = new RgbColor((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }
}

public sealed class RgbColorJsonConverter : JsonConverter<RgbColor>
{
    public override RgbColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.TokenType == JsonTokenType.String && RgbColor.TryParse(reader.GetString(), out var color)
            ? color
            : throw new JsonException("Expected a colour like \"#RRGGBB\".");

    public override void Write(Utf8JsonWriter writer, RgbColor value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
