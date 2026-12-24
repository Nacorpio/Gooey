using System.Text.Json;

namespace Gooey.Ai;

/// <summary>The format that the reply to an <see cref="AiChatRequest"/> must have: JSON that matches a JSON Schema.</summary>
/// <remarks>
/// <para>A provider sends the schema to the model and then checks the reply with <see cref="TryValidate"/>, so a reply that does not match surfaces as <see cref="AiErrorKind.InvalidResponse"/>. The check covers the keywords <c>type</c>, <c>enum</c>, <c>const</c>, <c>properties</c>, <c>required</c>, <c>additionalProperties</c>, <c>items</c>, <c>minItems</c>, <c>maxItems</c>, <c>minLength</c>, <c>maxLength</c>, <c>minimum</c>, <c>maximum</c>, <c>allOf</c>, <c>anyOf</c>, <c>oneOf</c> and local <c>$ref</c>s. Other keywords are sent to the model but not checked.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var format = AiResponseFormat.JsonSchema("weather", """{"type":"object","properties":{"city":{"type":"string"}},"required":["city"]}""");
/// var request = new AiChatRequest("openai/gpt-4o-mini", [AiChatMessage.User("Where is it sunny?")]) { ResponseFormat = format };
/// </code>
/// </example>
public sealed class AiResponseFormat
{
    /// <summary>Creates a format from an already parsed schema.</summary>
    private AiResponseFormat(string name, JsonElement schema, bool strict)
    {
        Name = name;
        Schema = schema;
        Strict = strict;
    }

    /// <summary>Gets the name of the schema, which the model sees.</summary>
    public string Name { get; }

    /// <summary>Gets the JSON Schema that the reply must match.</summary>
    public JsonElement Schema { get; }

    /// <summary>Gets whether the provider is asked to follow the schema exactly. Providers treat this as a best effort.</summary>
    public bool Strict { get; }

    /// <summary>Creates a format that asks for JSON that matches a JSON Schema.</summary>
    /// <param name="name">The name of the schema, using letters, digits, underscores and dashes.</param>
    /// <param name="schema">The JSON Schema, as JSON text.</param>
    /// <param name="strict">Whether to ask the provider to follow the schema exactly. The default is <see langword="true"/>.</param>
    /// <returns>The format.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="schema"/> is empty, or <paramref name="schema"/> is not a JSON object or a boolean.</exception>
    public static AiResponseFormat JsonSchema(string name, string schema, bool strict = true)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(schema);

        try
        {
            using var document = JsonDocument.Parse(schema);
            var root = document.RootElement;
            if (root.ValueKind is not (JsonValueKind.Object or JsonValueKind.True or JsonValueKind.False))
                throw new ArgumentException("The schema must be a JSON object.", nameof(schema));

            return new AiResponseFormat(name, root.Clone(), strict);
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("The schema is not valid JSON.", nameof(schema), exception);
        }
    }

    /// <summary>Checks whether a reply matches the schema.</summary>
    /// <param name="json">The text of the reply.</param>
    /// <param name="reason">When the reply does not match, what is wrong and where, such as <c>$.city: expected a string</c>; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the reply is valid JSON that matches the schema.</returns>
    public bool TryValidate(string json, out string? reason)
    {
        ArgumentNullException.ThrowIfNull(json);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            reason = $"The reply is not valid JSON: {exception.Message}";
            return false;
        }

        using (document)
        {
            reason = JsonSchemaValidator.Validate(Schema, document.RootElement);
            return reason is null;
        }
    }
}
