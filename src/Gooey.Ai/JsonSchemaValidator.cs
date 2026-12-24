using System.Globalization;
using System.Text.Json;

namespace Gooey.Ai;

/// <summary>Checks a JSON value against the subset of JSON Schema that <see cref="AiResponseFormat"/> documents.</summary>
internal static class JsonSchemaValidator
{
    /// <summary>The deepest chain of <c>$ref</c>s that is followed, which stops schemas that refer to themselves without consuming the value.</summary>
    private const int MaxRefDepth = 64;

    /// <summary>Checks a value.</summary>
    /// <param name="schema">The schema.</param>
    /// <param name="value">The value.</param>
    /// <returns>What is wrong and where, or <see langword="null"/> when the value matches.</returns>
    public static string? Validate(JsonElement schema, JsonElement value) => Check(schema, schema, value, "$", 0);

    /// <summary>Checks a value against one schema.</summary>
    private static string? Check(JsonElement root, JsonElement schema, JsonElement value, string path, int refDepth)
    {
        if (schema.ValueKind == JsonValueKind.True)
            return null;

        if (schema.ValueKind == JsonValueKind.False)
            return $"{path}: no value is allowed here";

        if (schema.ValueKind != JsonValueKind.Object)
            return null;

        if (schema.TryGetProperty("$ref", out var reference) && reference.ValueKind == JsonValueKind.String)
        {
            if (refDepth >= MaxRefDepth || Resolve(root, reference.GetString()!) is not { } target)
                return $"{path}: the reference '{reference.GetString()}' cannot be resolved";

            if (Check(root, target, value, path, refDepth + 1) is { } referenced)
                return referenced;
        }

        if (schema.TryGetProperty("type", out var type) && !MatchesType(type, value))
            return $"{path}: expected {Describe(type)} but found {KindName(value)}";

        if (schema.TryGetProperty("const", out var constant) && !JsonElement.DeepEquals(constant, value))
            return $"{path}: expected the constant {constant.GetRawText()}";

        if (schema.TryGetProperty("enum", out var members) && members.ValueKind == JsonValueKind.Array)
        {
            var found = false;
            foreach (var member in members.EnumerateArray())
            {
                if (JsonElement.DeepEquals(member, value))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                return $"{path}: {value.GetRawText()} is not one of the allowed values";
        }

        if (CheckComposition(root, schema, value, path, refDepth) is { } composed)
            return composed;

        return value.ValueKind switch
        {
            JsonValueKind.Object => CheckObject(root, schema, value, path, refDepth),
            JsonValueKind.Array => CheckArray(root, schema, value, path, refDepth),
            JsonValueKind.String => CheckString(schema, value, path),
            JsonValueKind.Number => CheckNumber(schema, value, path),
            _ => null,
        };
    }

    /// <summary>Checks <c>allOf</c>, <c>anyOf</c> and <c>oneOf</c>.</summary>
    private static string? CheckComposition(JsonElement root, JsonElement schema, JsonElement value, string path, int refDepth)
    {
        if (schema.TryGetProperty("allOf", out var all) && all.ValueKind == JsonValueKind.Array)
        {
            foreach (var part in all.EnumerateArray())
            {
                if (Check(root, part, value, path, refDepth) is { } failure)
                    return failure;
            }
        }

        if (schema.TryGetProperty("anyOf", out var any) && any.ValueKind == JsonValueKind.Array)
        {
            string? first = null;
            foreach (var part in any.EnumerateArray())
            {
                var failure = Check(root, part, value, path, refDepth);
                if (failure is null)
                {
                    first = null;
                    goto anyMatched;
                }

                first ??= failure;
            }

            if (any.GetArrayLength() > 0)
                return $"{path}: matches none of the allowed shapes ({first})";
        }

        anyMatched:
        if (schema.TryGetProperty("oneOf", out var one) && one.ValueKind == JsonValueKind.Array)
        {
            var matches = 0;
            string? first = null;
            foreach (var part in one.EnumerateArray())
            {
                var failure = Check(root, part, value, path, refDepth);
                if (failure is null)
                    matches++;
                else
                    first ??= failure;
            }

            if (matches == 0 && one.GetArrayLength() > 0)
                return $"{path}: matches none of the allowed shapes ({first})";

            if (matches > 1)
                return $"{path}: matches {matches.ToString(CultureInfo.InvariantCulture)} shapes but must match exactly one";
        }

        return null;
    }

    /// <summary>Checks the keywords of objects.</summary>
    private static string? CheckObject(JsonElement root, JsonElement schema, JsonElement value, string path, int refDepth)
    {
        if (schema.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array)
        {
            foreach (var name in required.EnumerateArray())
            {
                if (name.ValueKind == JsonValueKind.String && !value.TryGetProperty(name.GetString()!, out _))
                    return $"{path}: the property '{name.GetString()}' is required";
            }
        }

        var hasProperties = schema.TryGetProperty("properties", out var properties) && properties.ValueKind == JsonValueKind.Object;
        schema.TryGetProperty("additionalProperties", out var additional);

        foreach (var member in value.EnumerateObject())
        {
            var memberPath = $"{path}.{member.Name}";
            if (hasProperties && properties.TryGetProperty(member.Name, out var memberSchema))
            {
                if (Check(root, memberSchema, member.Value, memberPath, refDepth) is { } failure)
                    return failure;
            }
            else if (additional.ValueKind == JsonValueKind.False)
            {
                return $"{memberPath}: the property is not allowed";
            }
            else if (additional.ValueKind == JsonValueKind.Object && Check(root, additional, member.Value, memberPath, refDepth) is { } extra)
            {
                return extra;
            }
        }

        return null;
    }

    /// <summary>Checks the keywords of arrays.</summary>
    private static string? CheckArray(JsonElement root, JsonElement schema, JsonElement value, string path, int refDepth)
    {
        var length = value.GetArrayLength();
        if (schema.TryGetProperty("minItems", out var min) && min.TryGetInt32(out var minItems) && length < minItems)
            return $"{path}: expected at least {minItems.ToString(CultureInfo.InvariantCulture)} items but found {length.ToString(CultureInfo.InvariantCulture)}";

        if (schema.TryGetProperty("maxItems", out var max) && max.TryGetInt32(out var maxItems) && length > maxItems)
            return $"{path}: expected at most {maxItems.ToString(CultureInfo.InvariantCulture)} items but found {length.ToString(CultureInfo.InvariantCulture)}";

        if (schema.TryGetProperty("items", out var items) && items.ValueKind is JsonValueKind.Object or JsonValueKind.False)
        {
            var index = 0;
            foreach (var item in value.EnumerateArray())
            {
                if (Check(root, items, item, $"{path}[{index.ToString(CultureInfo.InvariantCulture)}]", refDepth) is { } failure)
                    return failure;

                index++;
            }
        }

        return null;
    }

    /// <summary>Checks the keywords of strings.</summary>
    private static string? CheckString(JsonElement schema, JsonElement value, string path)
    {
        var length = value.GetString()!.Length;
        if (schema.TryGetProperty("minLength", out var min) && min.TryGetInt32(out var minLength) && length < minLength)
            return $"{path}: expected at least {minLength.ToString(CultureInfo.InvariantCulture)} characters";

        if (schema.TryGetProperty("maxLength", out var max) && max.TryGetInt32(out var maxLength) && length > maxLength)
            return $"{path}: expected at most {maxLength.ToString(CultureInfo.InvariantCulture)} characters";

        return null;
    }

    /// <summary>Checks the keywords of numbers.</summary>
    private static string? CheckNumber(JsonElement schema, JsonElement value, string path)
    {
        if (!value.TryGetDouble(out var number))
            return null;

        if (schema.TryGetProperty("minimum", out var min) && min.TryGetDouble(out var minimum) && number < minimum)
            return $"{path}: {value.GetRawText()} is below the minimum {min.GetRawText()}";

        if (schema.TryGetProperty("maximum", out var max) && max.TryGetDouble(out var maximum) && number > maximum)
            return $"{path}: {value.GetRawText()} is above the maximum {max.GetRawText()}";

        return null;
    }

    /// <summary>Gets whether a value has one of the types a <c>type</c> keyword lists.</summary>
    private static bool MatchesType(JsonElement type, JsonElement value)
    {
        if (type.ValueKind == JsonValueKind.String)
            return MatchesName(type.GetString(), value);

        if (type.ValueKind == JsonValueKind.Array)
        {
            foreach (var name in type.EnumerateArray())
            {
                if (name.ValueKind == JsonValueKind.String && MatchesName(name.GetString(), value))
                    return true;
            }

            return false;
        }

        return true;
    }

    /// <summary>Gets whether a value has the JSON Schema type <paramref name="name"/>.</summary>
    private static bool MatchesName(string? name, JsonElement value) => name switch
    {
        "object" => value.ValueKind == JsonValueKind.Object,
        "array" => value.ValueKind == JsonValueKind.Array,
        "string" => value.ValueKind == JsonValueKind.String,
        "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        "null" => value.ValueKind == JsonValueKind.Null,
        "number" => value.ValueKind == JsonValueKind.Number,
        "integer" => value.ValueKind == JsonValueKind.Number && IsInteger(value),
        _ => true,
    };

    /// <summary>Gets whether a number has no fractional part, so <c>2.0</c> is an integer as JSON Schema says.</summary>
    private static bool IsInteger(JsonElement value) => value.TryGetInt64(out _) || (value.TryGetDouble(out var number) && Math.Floor(number) == number && !double.IsInfinity(number));

    /// <summary>Describes a <c>type</c> keyword for a message.</summary>
    private static string Describe(JsonElement type) => type.ValueKind == JsonValueKind.String ? $"a value of type {type.GetString()}" : $"a value of type {type.GetRawText()}";

    /// <summary>Gets the name of the JSON type of a value.</summary>
    private static string KindName(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Object => "an object",
        JsonValueKind.Array => "an array",
        JsonValueKind.String => "a string",
        JsonValueKind.Number => "a number",
        JsonValueKind.Null => "null",
        _ => "a boolean",
    };

    /// <summary>Finds the schema a local <c>$ref</c> points to.</summary>
    /// <returns>The schema, or <see langword="null"/> when the reference is not local or does not exist.</returns>
    private static JsonElement? Resolve(JsonElement root, string reference)
    {
        if (reference == "#")
            return root;

        if (!reference.StartsWith("#/", StringComparison.Ordinal))
            return null;

        var current = root;
        foreach (var raw in reference[2..].Split('/'))
        {
            var part = raw.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(part, out current))
                return null;
        }

        return current;
    }
}
