using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Gooey.Generators;

/// <summary>Turns each record marked with <c>[Command]</c> into a Command registry entry and a factory that builds it from its arguments without reflection.</summary>
/// <remarks>
/// <para>The generated part implements <c>Gooey.Commands.ICommand&lt;TSelf&gt;</c>, so <c>CommandRegistry.Register</c> can bind a handler to the Command through static abstract members, which works under NativeAOT.</para>
/// <para>The registry entry carries the record's XML summary as the Command's description and a JSON schema of its parameters, which Agents read to call the Command as a tool (ADR-0010).</para>
/// <para>It reports an error for a Command without a Command Risk, for two Commands with the same name, for a Command that is not a top-level, non-generic partial record, and for a Command without an XML summary.</para>
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class CommandGenerator : IIncrementalGenerator
{
    /// <summary>The metadata name of the attribute that marks a Command.</summary>
    private const string AttributeName = "Gooey.Commands.CommandAttribute";

    /// <summary>The diagnostic category of the Command generator.</summary>
    private const string Category = "Gooey.Commands";

    /// <summary>Reported for a Command that does not declare its Command Risk.</summary>
    public static readonly DiagnosticDescriptor MissingRisk = new(
        "GOOEY0001",
        "Command has no Command Risk",
        "The Command '{0}' has no Command Risk; set Risk in its [Command] attribute",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>Reported for each Command whose name another Command already uses.</summary>
    public static readonly DiagnosticDescriptor DuplicateName = new(
        "GOOEY0002",
        "Two Commands have the same name",
        "The Command '{0}' uses the name '{1}', which the Command '{2}' already uses",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>Reported for a Command that the generator cannot extend.</summary>
    public static readonly DiagnosticDescriptor NotPartialRecord = new(
        "GOOEY0003",
        "Command is not a top-level partial record",
        "The Command '{0}' must be a top-level, non-generic partial record",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>Reported for a Command without an XML summary, which is the tool description an Agent reads.</summary>
    public static readonly DiagnosticDescriptor MissingSummary = new(
        "GOOEY0004",
        "Command has no XML summary",
        "The Command '{0}' has no XML summary; document what it does, since the summary is the tool description an Agent reads",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var commands = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeName,
            static (node, _) => node is TypeDeclarationSyntax,
            static (attributeContext, _) => CommandModel.From(attributeContext));

        context.RegisterSourceOutput(commands.Collect(), static (output, models) => Emit(output, models));
    }

    /// <summary>Reports the diagnostics of all Commands, and generates the source of the valid ones.</summary>
    /// <param name="output">The context to add sources and diagnostics to.</param>
    /// <param name="models">The Commands of the compilation.</param>
    private static void Emit(SourceProductionContext output, ImmutableArray<CommandModel> models)
    {
        var firstByName = new Dictionary<string, CommandModel>(StringComparer.Ordinal);

        foreach (var model in models)
        {
            var valid = true;

            if (!model.IsPartialRecord)
            {
                output.ReportDiagnostic(Diagnostic.Create(NotPartialRecord, model.Location.ToLocation(), model.TypeName));
                valid = false;
            }

            if (model.Risk is null)
            {
                output.ReportDiagnostic(Diagnostic.Create(MissingRisk, model.Location.ToLocation(), model.TypeName));
                valid = false;
            }

            if (model.Description is null)
            {
                output.ReportDiagnostic(Diagnostic.Create(MissingSummary, model.Location.ToLocation(), model.TypeName));
                valid = false;
            }

            if (firstByName.TryGetValue(model.Name, out var first))
            {
                output.ReportDiagnostic(Diagnostic.Create(DuplicateName, model.Location.ToLocation(), model.TypeName, model.Name, first.TypeName));
                valid = false;
            }
            else
            {
                firstByName.Add(model.Name, model);
            }

            if (valid)
                output.AddSource($"{model.FullName}.g.cs", Render(model));
        }
    }

    /// <summary>Renders the generated part of a Command record.</summary>
    /// <param name="model">The Command.</param>
    /// <returns>The C# source.</returns>
    private static string Render(CommandModel model)
    {
        var source = new StringBuilder();

        source.Append("// <auto-generated/>\n#nullable enable\n\n");

        if (model.Namespace.Length > 0)
            source.Append("namespace ").Append(model.Namespace).Append(";\n\n");

        source
            .Append("partial record ").Append(model.TypeName)
            .Append(" : global::Gooey.Commands.ICommand<").Append(model.QualifiedName).Append(">\n{\n")
            .Append("    /// <summary>Gets the Command registry entry of this Command.</summary>\n")
            .Append("    public static global::Gooey.Commands.CommandDescriptor Descriptor { get; } = new(")
            .Append(SymbolDisplay.FormatLiteral(model.Name, quote: true))
            .Append(", global::Gooey.Commands.CommandRisk.").Append(model.Risk)
            .Append(",\n        ").Append(SymbolDisplay.FormatLiteral(model.Description!, quote: true))
            .Append(",\n        ").Append(SymbolDisplay.FormatLiteral(model.ParameterSchema, quote: true)).Append(");\n\n")
            .Append("    /// <summary>Creates this Command from its arguments.</summary>\n")
            .Append("    /// <param name=\"arguments\">The arguments, keyed by parameter name.</param>\n")
            .Append("    /// <returns>The Command.</returns>\n")
            .Append("    public static ").Append(model.QualifiedName)
            .Append(" Create(global::Gooey.Commands.CommandArguments arguments) =>\n")
            .Append("        new(").Append(model.Arguments).Append(");\n")
            .Append("}\n");

        return source.ToString();
    }

    /// <summary>What the generator needs to know about one Command record, comparable by value so the generator stays incremental.</summary>
    /// <param name="Namespace">The namespace of the record, or an empty string for the global namespace.</param>
    /// <param name="TypeName">The name of the record.</param>
    /// <param name="FullName">The name of the record with its namespace, without <c>global::</c>.</param>
    /// <param name="QualifiedName">The fully qualified name of the record, with <c>global::</c>.</param>
    /// <param name="Name">The stable name of the Command.</param>
    /// <param name="Risk">The name of the Command Risk member, or <see langword="null"/> when none is declared.</param>
    /// <param name="IsPartialRecord"><see langword="true"/> when the record is a top-level, non-generic partial record.</param>
    /// <param name="Arguments">The C# argument list that reads each constructor parameter from <c>arguments</c>.</param>
    /// <param name="Description">The record's XML summary as plain text, or <see langword="null"/> when it has none.</param>
    /// <param name="ParameterSchema">The JSON schema of the constructor parameters.</param>
    /// <param name="Location">Where the record is declared.</param>
    private sealed record CommandModel(
        string Namespace,
        string TypeName,
        string FullName,
        string QualifiedName,
        string Name,
        string? Risk,
        bool IsPartialRecord,
        string Arguments,
        string? Description,
        string ParameterSchema,
        LocationInfo Location)
    {
        /// <summary>Reads a Command record from the attribute that marks it.</summary>
        /// <param name="context">The attribute and the type it marks.</param>
        /// <returns>The Command.</returns>
        public static CommandModel From(GeneratorAttributeSyntaxContext context)
        {
            var type = (INamedTypeSymbol)context.TargetSymbol;
            var syntax = (TypeDeclarationSyntax)context.TargetNode;
            var attribute = context.Attributes[0];

            var name = attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is string value ? value : "";

            string? risk = null;
            foreach (var argument in attribute.NamedArguments)
            {
                if (argument.Key == "Risk" && argument.Value.Type is INamedTypeSymbol riskType)
                    risk = riskType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(field => Equals(field.ConstantValue, argument.Value.Value))?.Name;
            }

            var isPartialRecord = type.IsRecord
                && !type.IsValueType
                && type.ContainingType is null
                && type.TypeParameters.Length == 0
                && syntax.Modifiers.Any(SyntaxKind.PartialKeyword);

            var ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();

            var parameters = PrimaryConstructor(type, syntax)?.Parameters ?? [];
            var documentation = CommandDocumentation.From(type);

            return new(
                ns,
                type.Name,
                ns.Length > 0 ? $"{ns}.{type.Name}" : type.Name,
                type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                name,
                risk,
                isPartialRecord,
                string.Join(", ", parameters.Select(RenderArgument)),
                documentation.Summary,
                CommandSchema.Write(parameters, documentation.Parameters),
                LocationInfo.From(syntax.Identifier.GetLocation()));
        }

        /// <summary>Finds the primary constructor of the record.</summary>
        /// <param name="type">The record.</param>
        /// <param name="syntax">The declaration with the primary constructor.</param>
        /// <returns>The constructor, or <see langword="null"/> when the record has no parameter list.</returns>
        private static IMethodSymbol? PrimaryConstructor(INamedTypeSymbol type, TypeDeclarationSyntax syntax) =>
            syntax.ParameterList is null
                ? null
                : type.InstanceConstructors.FirstOrDefault(candidate =>
                    candidate.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() == syntax));

        /// <summary>Renders the expression that reads one parameter from <c>arguments</c>.</summary>
        /// <param name="parameter">The constructor parameter.</param>
        /// <returns>The C# expression.</returns>
        private static string RenderArgument(IParameterSymbol parameter)
        {
            var type = parameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
                SymbolDisplayMiscellaneousOptions.UseSpecialTypes | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier));
            var name = SymbolDisplay.FormatLiteral(parameter.Name, quote: true);

            return parameter.HasExplicitDefaultValue
                ? $"arguments.GetOptional<{type}>({name}, {RenderDefault(parameter, type)})"
                : $"arguments.Get<{type}>({name})";
        }

        /// <summary>Renders the default value of an optional parameter as a C# expression.</summary>
        /// <param name="parameter">The optional parameter.</param>
        /// <param name="type">The fully qualified type of the parameter.</param>
        /// <returns>The C# expression.</returns>
        private static string RenderDefault(IParameterSymbol parameter, string type) => parameter.ExplicitDefaultValue switch
        {
            null => "default",
            string text => SymbolDisplay.FormatLiteral(text, quote: true),
            char character => SymbolDisplay.FormatLiteral(character, quote: true),
            bool flag => flag ? "true" : "false",
            var value => $"({type})({Convert.ToString(value, CultureInfo.InvariantCulture)})",
        };
    }

    /// <summary>A source location that, unlike <see cref="Location"/>, keeps no syntax tree alive.</summary>
    /// <param name="FilePath">The path of the source file.</param>
    /// <param name="Span">The span in the file.</param>
    /// <param name="LineSpan">The lines and columns of the span.</param>
    private sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
    {
        /// <summary>Copies a location.</summary>
        /// <param name="location">The location in a syntax tree.</param>
        /// <returns>The copy.</returns>
        public static LocationInfo From(Location location) =>
            new(location.SourceTree?.FilePath ?? "", location.SourceSpan, location.GetLineSpan().Span);

        /// <summary>Creates a <see cref="Location"/> for a diagnostic.</summary>
        /// <returns>The location.</returns>
        public Location ToLocation() => Location.Create(FilePath, Span, LineSpan);
    }
}
