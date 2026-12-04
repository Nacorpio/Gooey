using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;

namespace Gooey.Generators;

/// <summary>Writes the JSON schema of a Command's parameters, which an Agent reads as the input schema of the Command's tool.</summary>
/// <remarks>
/// <para>Each primary constructor parameter becomes a property with its JSON type, its documentation as <c>description</c>, and its default value as <c>default</c>. Parameters without a default are <c>required</c>.</para>
/// <para>Enums are strings limited to their member names, sequences are arrays, and a type the schema cannot describe gets no type constraint.</para>
/// </remarks>
internal static class CommandSchema
{
    /// <summary>Writes the schema of a Command's parameters.</summary>
    /// <param name="parameters">The primary constructor parameters of the Command record.</param>
    /// <param name="documentation">The documentation of the parameters, keyed by parameter name.</param>
    /// <returns>The JSON schema, as compact JSON text.</returns>
    public static string Write(IEnumerable<IParameterSymbol> parameters, IReadOnlyDictionary<string, string> documentation)
    {
        var json = new StringBuilder();
        var required = new List<string>();

        json.Append("{\"type\":\"object\",\"properties\":{");

        var first = true;
        foreach (var parameter in parameters)
        {
            if (!first)
                json.Append(',');

            first = false;

            AppendString(json, parameter.Name);
            json.Append(":{");
            AppendType(json, parameter.Type, parameter.NullableAnnotation == NullableAnnotation.Annotated);

            if (documentation.TryGetValue(parameter.Name, out var description))
            {
                AppendSeparator(json);
                json.Append("\"description\":");
                AppendString(json, description);
            }

            if (parameter.HasExplicitDefaultValue)
                AppendDefault(json, parameter);
            else
                required.Add(parameter.Name);

            json.Append('}');
        }

        json.Append('}');

        if (required.Count > 0)
        {
            json.Append(",\"required\":[");

            for (var index = 0; index < required.Count; index++)
            {
                if (index > 0)
                    json.Append(',');

                AppendString(json, required[index]);
            }

            json.Append(']');
        }

        json.Append(",\"additionalProperties\":false}");

        return json.ToString();
    }

    /// <summary>Appends the keywords that describe a type, without braces.</summary>
    /// <param name="json">The schema being written, inside a schema object.</param>
    /// <param name="type">The type of the value.</param>
    /// <param name="nullable"><see langword="true"/> when the value may also be <see langword="null"/>.</param>
    private static void AppendType(StringBuilder json, ITypeSymbol type, bool nullable)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableValue)
        {
            AppendType(json, nullableValue.TypeArguments[0], nullable: true);
            return;
        }

        var name = JsonTypeName(type);
        if (name is null)
            return;

        json.Append("\"type\":");
        if (nullable)
            json.Append("[\"").Append(name).Append("\",\"null\"]");
        else
            json.Append('"').Append(name).Append('"');

        AppendConstraints(json, type);
    }

    /// <summary>Gets the JSON type of the values of a .NET type.</summary>
    /// <param name="type">The type, not <see cref="Nullable{T}"/>.</param>
    /// <returns>The JSON type name, or <see langword="null"/> when the schema cannot describe the type.</returns>
    private static string? JsonTypeName(ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Enum)
            return "string";

        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
                return "boolean";
            case SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16
                or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64:
                return "integer";
            case SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal:
                return "number";
            case SpecialType.System_String or SpecialType.System_Char:
                return "string";
        }

        if (StringFormat(type) is not null)
            return "string";

        if (DictionaryValueType(type) is not null)
            return "object";

        return ElementType(type) is not null ? "array" : null;
    }

    /// <summary>Appends the keywords that narrow a type beyond its JSON type, such as the members of an enum.</summary>
    /// <param name="json">The schema being written, after its <c>type</c>.</param>
    /// <param name="type">The type, not <see cref="Nullable{T}"/>.</param>
    private static void AppendConstraints(StringBuilder json, ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Enum)
        {
            json.Append(",\"enum\":[");

            var first = true;
            foreach (var member in EnumMembers(type))
            {
                if (!first)
                    json.Append(',');

                first = false;
                AppendString(json, member.Name);
            }

            json.Append(']');
            return;
        }

        if (type.SpecialType is SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64)
        {
            json.Append(",\"minimum\":0");
            return;
        }

        if (type.SpecialType == SpecialType.System_Char)
        {
            json.Append(",\"minLength\":1,\"maxLength\":1");
            return;
        }

        if (StringFormat(type) is { } format)
        {
            json.Append(",\"format\":\"").Append(format).Append('"');
            return;
        }

        if (DictionaryValueType(type) is { } valueType)
        {
            json.Append(",\"additionalProperties\":{");
            AppendType(json, valueType, valueType.NullableAnnotation == NullableAnnotation.Annotated);
            json.Append('}');
            return;
        }

        if (ElementType(type) is { } elementType)
        {
            json.Append(",\"items\":{");
            AppendType(json, elementType, elementType.NullableAnnotation == NullableAnnotation.Annotated);
            json.Append('}');
        }
    }

    /// <summary>Gets the JSON string format of a type that JSON writes as a formatted string.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The format, such as <c>uuid</c> or <c>date-time</c>, or <see langword="null"/> for other types.</returns>
    private static string? StringFormat(ITypeSymbol type) => type.ToDisplayString() switch
    {
        "System.Guid" => "uuid",
        "System.DateTime" or "System.DateTimeOffset" => "date-time",
        "System.DateOnly" => "date",
        "System.TimeOnly" => "time",
        "System.Uri" => "uri",
        _ => null,
    };

    /// <summary>Gets the value type of a dictionary keyed by strings, which JSON writes as an object.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The value type, or <see langword="null"/> when the type is not such a dictionary.</returns>
    private static ITypeSymbol? DictionaryValueType(ITypeSymbol type)
    {
        foreach (var candidate in SelfAndInterfaces(type))
        {
            if (candidate.TypeArguments.Length == 2
                && candidate.TypeArguments[0].SpecialType == SpecialType.System_String
                && candidate.OriginalDefinition.ToDisplayString() is "System.Collections.Generic.IDictionary<TKey, TValue>" or "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>")
            {
                return candidate.TypeArguments[1];
            }
        }

        return null;
    }

    /// <summary>Gets the element type of an array or sequence, which JSON writes as an array.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The element type, or <see langword="null"/> when the type is not a sequence or is a string.</returns>
    private static ITypeSymbol? ElementType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
            return array.ElementType;

        if (type.SpecialType == SpecialType.System_String)
            return null;

        foreach (var candidate in SelfAndInterfaces(type))
        {
            if (candidate.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
                return candidate.TypeArguments[0];
        }

        return null;
    }

    /// <summary>Lists a type, when it is a constructed generic type, followed by all its interfaces.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The types to look for a collection interface in.</returns>
    private static IEnumerable<INamedTypeSymbol> SelfAndInterfaces(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol named)
            yield return named;

        foreach (var candidate in type.AllInterfaces)
            yield return candidate;
    }

    /// <summary>Lists the named members of an enum, in declaration order.</summary>
    /// <param name="type">The enum.</param>
    /// <returns>The members.</returns>
    private static IEnumerable<IFieldSymbol> EnumMembers(ITypeSymbol type) =>
        type.GetMembers().OfType<IFieldSymbol>().Where(static field => field.HasConstantValue);

    /// <summary>Appends the default value of an optional parameter, when JSON can write it.</summary>
    /// <param name="json">The schema of the parameter being written.</param>
    /// <param name="parameter">The optional parameter.</param>
    private static void AppendDefault(StringBuilder json, IParameterSymbol parameter)
    {
        var value = parameter.ExplicitDefaultValue;
        var type = parameter.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableValue
            ? nullableValue.TypeArguments[0]
            : parameter.Type;
        string? literal;

        if (value is null)
        {
            // A null default of a non-nullable value type, such as Guid id = default, is not null at run time, and JSON cannot write its zero value.
            var nullable = !parameter.Type.IsValueType || parameter.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
            literal = nullable ? "null" : null;
        }
        else if (type.TypeKind == TypeKind.Enum)
        {
            var member = EnumMembers(type).FirstOrDefault(field => Equals(field.ConstantValue, value));
            literal = member is null ? null : Quote(member.Name);
        }
        else
        {
            literal = value switch
            {
                string text => Quote(text),
                char character => Quote(character.ToString()),
                bool flag => flag ? "true" : "false",
                double number => double.IsNaN(number) || double.IsInfinity(number) ? null : number.ToString("R", CultureInfo.InvariantCulture),
                float number => float.IsNaN(number) || float.IsInfinity(number) ? null : number.ToString("R", CultureInfo.InvariantCulture),
                IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
                _ => null,
            };
        }

        if (literal is null)
            return;

        AppendSeparator(json);
        json.Append("\"default\":").Append(literal);
    }

    /// <summary>Appends a comma unless the schema object being written is still empty.</summary>
    /// <param name="json">The schema being written.</param>
    private static void AppendSeparator(StringBuilder json)
    {
        if (json[json.Length - 1] != '{')
            json.Append(',');
    }

    /// <summary>Writes a string as a JSON string literal.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The JSON string literal, with quotes.</returns>
    private static string Quote(string text)
    {
        var json = new StringBuilder();
        AppendString(json, text);

        return json.ToString();
    }

    /// <summary>Appends a string as a JSON string literal.</summary>
    /// <param name="json">The JSON being written.</param>
    /// <param name="text">The string.</param>
    private static void AppendString(StringBuilder json, string text)
    {
        json.Append('"');

        foreach (var character in text)
        {
            switch (character)
            {
                case '"':
                    json.Append("\\\"");
                    break;
                case '\\':
                    json.Append("\\\\");
                    break;
                case '\n':
                    json.Append("\\n");
                    break;
                case '\r':
                    json.Append("\\r");
                    break;
                case '\t':
                    json.Append("\\t");
                    break;
                case < ' ':
                    json.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    break;
                default:
                    json.Append(character);
                    break;
            }
        }

        json.Append('"');
    }
}
