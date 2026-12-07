using System.Text.Json;

namespace Gooey;

/// <summary>Reads a JSON value into a boxed Token value, or says why it cannot.</summary>
/// <param name="element">The JSON value.</param>
/// <param name="value">The value, when it could be read.</param>
/// <param name="error">Why it could not be read.</param>
/// <returns><see langword="true"/> when the value could be read.</returns>
internal delegate bool ReadThemeValue(JsonElement element, out object value, out string error);

/// <summary>A converter for one built-in Token type, made of a reader and a schema.</summary>
internal sealed class ThemeValueConverter : IThemeValueConverter
{
    /// <summary>The reader.</summary>
    private readonly ReadThemeValue _read;

    /// <summary>Writes the schema properties.</summary>
    private readonly Action<Utf8JsonWriter> _writeSchema;

    /// <summary>Creates a converter.</summary>
    /// <param name="valueType">The type of the values it reads.</param>
    /// <param name="read">The reader.</param>
    /// <param name="writeSchema">Writes the schema properties.</param>
    public ThemeValueConverter(Type valueType, ReadThemeValue read, Action<Utf8JsonWriter> writeSchema)
    {
        ValueType = valueType;
        _read = read;
        _writeSchema = writeSchema;
    }

    /// <inheritdoc/>
    public Type ValueType { get; }

    /// <inheritdoc/>
    public bool TryRead(JsonElement element, out object value, out string error) => _read(element, out value, out error);

    /// <inheritdoc/>
    public void WriteSchema(Utf8JsonWriter writer) => _writeSchema(writer);
}
