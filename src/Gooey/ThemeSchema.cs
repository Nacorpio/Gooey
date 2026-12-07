using System.Text;
using System.Text.Json;

namespace Gooey;

/// <summary>Makes the JSON schema of a Theme file from the Tokens of a registry.</summary>
/// <remarks>
/// <para>
/// The schema is made when it is asked for, so a Token declared since appears in it. Editors use it to complete and check
/// a Theme file, and an LLM can be given it to write a Theme. A Token whose type has no converter in the set is listed
/// without a type.
/// </para>
/// </remarks>
public static class ThemeSchema
{
    /// <summary>Makes the schema of a Theme file.</summary>
    /// <param name="registry">The registry whose Tokens the Theme can set.</param>
    /// <param name="converters">The converters that give the type of each Token, or <see langword="null"/> for the built-in ones.</param>
    /// <returns>The schema, as JSON text in the JSON Schema 2020-12 dialect.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/> is <see langword="null"/>.</exception>
    public static string Generate(TokenRegistry registry, ThemeValueConverters? converters = null)
    {
        ArgumentNullException.ThrowIfNull(registry);

        converters ??= new();

        var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString("$schema", "https://json-schema.org/draft/2020-12/schema");
            writer.WriteString("title", "Gooey Theme");
            writer.WriteString("type", "object");
            writer.WriteStartObject("properties");
            WriteText(writer, "name", "The name of the Theme.");
            WriteText(writer, "base", "The name of the Theme this one inherits from.");
            WriteTokens(writer, "tokens", registry, converters, "The Token values for every Theme Variant.");
            writer.WriteStartObject("variants");
            writer.WriteString("type", "object");
            writer.WriteString("description", "The Token values for one Theme Variant, by the name of the Variant, such as light, dark or high-contrast.");
            writer.WritePropertyName("additionalProperties");
            WriteTokensObject(writer, registry, converters);
            writer.WriteEndObject();
            writer.WriteEndObject();
            writer.WriteBoolean("additionalProperties", false);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }

    /// <summary>Writes a property that holds text.</summary>
    private static void WriteText(Utf8JsonWriter writer, string name, string description)
    {
        writer.WriteStartObject(name);
        writer.WriteString("type", "string");
        writer.WriteString("description", description);
        writer.WriteEndObject();
    }

    /// <summary>Writes a named property that holds Token values.</summary>
    private static void WriteTokens(Utf8JsonWriter writer, string name, TokenRegistry registry, ThemeValueConverters converters, string description)
    {
        writer.WritePropertyName(name);
        WriteTokensObject(writer, registry, converters, description);
    }

    /// <summary>Writes an object that has one property for each Token.</summary>
    private static void WriteTokensObject(Utf8JsonWriter writer, TokenRegistry registry, ThemeValueConverters converters, string? description = null)
    {
        writer.WriteStartObject();
        writer.WriteString("type", "object");
        if (description is not null)
            writer.WriteString("description", description);

        writer.WriteStartObject("properties");
        foreach (var token in registry.Tokens)
        {
            writer.WriteStartObject(token.Name);
            if (converters.TryGet(token.ValueType, out var converter))
                converter.WriteSchema(writer);

            writer.WriteString("description", token.Description);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
        writer.WriteBoolean("additionalProperties", false);
        writer.WriteEndObject();
    }
}
