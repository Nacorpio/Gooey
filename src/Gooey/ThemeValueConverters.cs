using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace Gooey;

/// <summary>The converters a <see cref="ThemeLoader"/> reads Token values with, by the type of the value.</summary>
/// <remarks>
/// <para>
/// A new set holds the converters for the types Gooey reads: <see cref="Color"/> (any CSS color text), <see cref="float"/>,
/// <see cref="double"/> and <see cref="int"/> (a JSON number), <see cref="bool"/>, <see cref="string"/>, <see cref="TimeSpan"/> (a number of
/// milliseconds, or text such as <c>"200ms"</c> or <c>"0.2s"</c>) and <see cref="Font"/> (an object with <c>family</c> and <c>size</c>).
/// <see cref="Add"/> adds a converter, or replaces the one for its type.
/// </para>
/// </remarks>
public sealed class ThemeValueConverters
{
    /// <summary>The converters, by value type.</summary>
    private readonly Dictionary<Type, IThemeValueConverter> _converters = [];

    /// <summary>Creates a set with the converters for the built-in types.</summary>
    public ThemeValueConverters()
    {
        Add(new ThemeValueConverter(typeof(Color), ReadColor, static writer => writer.WriteString("type", "string")));
        Add(new ThemeValueConverter(typeof(float), ReadSingle, static writer => writer.WriteString("type", "number")));
        Add(new ThemeValueConverter(typeof(double), ReadDouble, static writer => writer.WriteString("type", "number")));
        Add(new ThemeValueConverter(typeof(int), ReadInt32, static writer => writer.WriteString("type", "integer")));
        Add(new ThemeValueConverter(typeof(bool), ReadBoolean, static writer => writer.WriteString("type", "boolean")));
        Add(new ThemeValueConverter(typeof(string), ReadString, static writer => writer.WriteString("type", "string")));
        Add(new ThemeValueConverter(typeof(TimeSpan), ReadTimeSpan, WriteTimeSpanSchema));
        Add(new ThemeValueConverter(typeof(Font), ReadFont, WriteFontSchema));
    }

    /// <summary>Adds a converter, replacing the one for the same value type.</summary>
    /// <param name="converter">The converter.</param>
    /// <exception cref="ArgumentNullException"><paramref name="converter"/> is <see langword="null"/>.</exception>
    public void Add(IThemeValueConverter converter)
    {
        ArgumentNullException.ThrowIfNull(converter);

        _converters[converter.ValueType] = converter;
    }

    /// <summary>Finds the converter for a value type.</summary>
    /// <param name="valueType">The type of the Token's value.</param>
    /// <param name="converter">The converter, when there is one.</param>
    /// <returns><see langword="true"/> when a converter reads <paramref name="valueType"/>.</returns>
    public bool TryGet(Type valueType, [NotNullWhen(true)] out IThemeValueConverter? converter)
    {
        ArgumentNullException.ThrowIfNull(valueType);

        return _converters.TryGetValue(valueType, out converter);
    }

    /// <summary>Reads a color from CSS color text.</summary>
    private static bool ReadColor(JsonElement element, out object value, out string error)
    {
        value = default(Color);
        error = "A color is text such as \"#2E7D32\" or \"oklch(70% 0.1 200)\".";
        if (element.ValueKind != JsonValueKind.String)
            return false;

        if (!CssColor.TryParse(element.GetString(), out var color, out var colorError))
        {
            error = colorError;

            return false;
        }

        value = color.ToColor();
        error = "";

        return true;
    }

    /// <summary>Reads a <see cref="float"/> from a JSON number.</summary>
    private static bool ReadSingle(JsonElement element, out object value, out string error)
    {
        value = 0f;
        error = "A number is expected.";
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetSingle(out var number) || !float.IsFinite(number))
            return false;

        value = number;

        return true;
    }

    /// <summary>Reads a <see cref="double"/> from a JSON number.</summary>
    private static bool ReadDouble(JsonElement element, out object value, out string error)
    {
        value = 0d;
        error = "A number is expected.";
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetDouble(out var number))
            return false;

        value = number;

        return true;
    }

    /// <summary>Reads an <see cref="int"/> from a JSON number without a fraction.</summary>
    private static bool ReadInt32(JsonElement element, out object value, out string error)
    {
        value = 0;
        error = "A whole number is expected.";
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out var number))
            return false;

        value = number;

        return true;
    }

    /// <summary>Reads a <see cref="bool"/>.</summary>
    private static bool ReadBoolean(JsonElement element, out object value, out string error)
    {
        value = false;
        error = "true or false is expected.";
        if (element.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            return false;

        value = element.GetBoolean();

        return true;
    }

    /// <summary>Reads a <see cref="string"/>.</summary>
    private static bool ReadString(JsonElement element, out object value, out string error)
    {
        value = "";
        error = "Text is expected.";
        if (element.ValueKind != JsonValueKind.String)
            return false;

        value = element.GetString() ?? "";

        return true;
    }

    /// <summary>Reads a <see cref="TimeSpan"/> from milliseconds, or from text ending in <c>ms</c> or <c>s</c>.</summary>
    private static bool ReadTimeSpan(JsonElement element, out object value, out string error)
    {
        value = TimeSpan.Zero;
        error = "A duration is a number of milliseconds, or text such as \"200ms\" or \"0.2s\".";
        double amount;
        if (element.ValueKind == JsonValueKind.Number)
        {
            if (!element.TryGetDouble(out amount))
                return false;
        }
        else if (element.ValueKind == JsonValueKind.String)
        {
            var text = element.GetString().AsSpan().Trim();
            var scale = 1d;
            if (text.EndsWith("ms", StringComparison.Ordinal))
                text = text[..^2];
            else if (text.EndsWith('s'))
            {
                text = text[..^1];
                scale = 1000d;
            }
            else
                return false;

            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out amount))
                return false;

            amount *= scale;
        }
        else
            return false;

        if (!double.IsFinite(amount) || amount < 0d || amount > TimeSpan.MaxValue.TotalMilliseconds)
        {
            error = "A duration cannot be negative or too long.";

            return false;
        }

        value = TimeSpan.FromMilliseconds(amount);

        return true;
    }

    /// <summary>Reads a <see cref="Font"/> from an object with a family and a size.</summary>
    private static bool ReadFont(JsonElement element, out object value, out string error)
    {
        value = default(Font);
        error = "A font is an object such as { \"family\": \"Inter\", \"size\": 14 }.";
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty("family", out var family) || family.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(family.GetString())
            || !element.TryGetProperty("size", out var size) || size.ValueKind != JsonValueKind.Number || !size.TryGetSingle(out var points) || !(points > 0f) || !float.IsFinite(points))
            return false;

        foreach (var property in element.EnumerateObject())
        {
            if (property.Name is not ("family" or "size"))
            {
                error = $"A font has a family and a size, not '{property.Name}'.";

                return false;
            }
        }

        value = new Font(family.GetString()!, points);

        return true;
    }

    /// <summary>Writes the schema of a duration: milliseconds as a number, or text such as <c>"200ms"</c>.</summary>
    private static void WriteTimeSpanSchema(Utf8JsonWriter writer)
    {
        writer.WriteStartArray("type");
        writer.WriteStringValue("number");
        writer.WriteStringValue("string");
        writer.WriteEndArray();
    }

    /// <summary>Writes the schema of a font.</summary>
    private static void WriteFontSchema(Utf8JsonWriter writer)
    {
        writer.WriteString("type", "object");
        writer.WriteStartObject("properties");
        writer.WriteStartObject("family");
        writer.WriteString("type", "string");
        writer.WriteEndObject();
        writer.WriteStartObject("size");
        writer.WriteString("type", "number");
        writer.WriteNumber("exclusiveMinimum", 0);
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.WriteStartArray("required");
        writer.WriteStringValue("family");
        writer.WriteStringValue("size");
        writer.WriteEndArray();
        writer.WriteBoolean("additionalProperties", false);
    }
}
