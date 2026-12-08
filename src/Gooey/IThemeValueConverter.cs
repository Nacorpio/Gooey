using System.Text.Json;

namespace Gooey;

/// <summary>Reads the JSON value of one Token type, so a Theme file can set Tokens of that type.</summary>
/// <remarks>
/// <para>
/// Gooey reads <see cref="Color"/>, <see cref="float"/>, <see cref="double"/>, <see cref="int"/>, <see cref="bool"/>,
/// <see cref="string"/>, <see cref="TimeSpan"/> and <see cref="Font"/> itself. An app or Extension that declares a Token
/// of another type adds a converter for it to <see cref="ThemeLoader.Converters"/>. A converter is written by hand, so
/// loading needs no reflection and works under NativeAOT.
/// </para>
/// </remarks>
public interface IThemeValueConverter
{
    /// <summary>Gets the type of the Token values this converter reads.</summary>
    public Type ValueType { get; }

    /// <summary>Reads a value.</summary>
    /// <param name="element">The JSON value.</param>
    /// <param name="value">The value, boxed, when it could be read.</param>
    /// <param name="error">Why the value could not be read, in one sentence that does not name the Token, which the caller adds.</param>
    /// <returns><see langword="true"/> when <paramref name="element"/> is a valid value of <see cref="ValueType"/>.</returns>
    public bool TryRead(JsonElement element, out object value, out string error);

    /// <summary>Writes what the JSON schema says about a value of this type, as properties of the schema object.</summary>
    /// <param name="writer">The writer, positioned inside the schema object of one Token.</param>
    public void WriteSchema(Utf8JsonWriter writer);
}
