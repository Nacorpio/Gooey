using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gooey.Generators;

/// <summary>Gives each property marked with <c>[SignalBindable]</c> a method that binds a Signal to it, without reflection.</summary>
/// <remarks>
/// <para>The generated method is named <c>Bind</c> followed by the property name, and calls the public <c>Gooey.Element.Bind</c>, so the built-in primitives and the Element handles of apps and Extensions bind the same way (ADR-0004).</para>
/// <para>It reports an error, at the name of the property, for each declaration it cannot bind.</para>
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class BindingGenerator : IIncrementalGenerator
{
    /// <summary>The metadata name of the attribute that marks a property.</summary>
    private const string AttributeName = "Gooey.SignalBindableAttribute";

    /// <summary>The diagnostic category of the Binding generator.</summary>
    private const string Category = "Gooey.Bindings";

    /// <summary>Reported for a property without a set accessor that can be called after construction.</summary>
    public static readonly DiagnosticDescriptor NotSettable = Describe(
        "GOOEY0101",
        "Bound property cannot be set",
        "The property '{0}' cannot be bound; it needs a set accessor that is not init-only");

    /// <summary>Reported for a static property, an indexer or an explicit interface implementation.</summary>
    public static readonly DiagnosticDescriptor NotInstanceProperty = Describe(
        "GOOEY0102",
        "Bound property is not an instance property",
        "The property '{0}' cannot be bound; it is static, an indexer or an explicit interface implementation");

    /// <summary>Reported for a property whose declaring type the generator cannot extend.</summary>
    public static readonly DiagnosticDescriptor NotPartialType = Describe(
        "GOOEY0103",
        "Bound property is not in a top-level partial type",
        "The property '{0}' cannot be bound; declare it in a top-level, non-generic partial class or struct that is not file-local");

    /// <summary>Reported for a property whose declaring type is not an Element handle.</summary>
    public static readonly DiagnosticDescriptor NoElement = Describe(
        "GOOEY0104",
        "Bound property belongs to no Element",
        "The property '{0}' cannot be bound; its type needs an implicit conversion to Gooey.Element, which the Binding ends with");

    /// <summary>Reported for a property of a struct that is not readonly, since a Binding sets a copy of the struct.</summary>
    public static readonly DiagnosticDescriptor MutableStruct = Describe(
        "GOOEY0105",
        "Bound property is in a mutable struct",
        "The property '{0}' cannot be bound; its struct must be readonly, because a Binding sets the property on a copy");

    /// <summary>Reported for a property whose type no Signal can hold.</summary>
    public static readonly DiagnosticDescriptor UnsupportedType = Describe(
        "GOOEY0106",
        "Bound property has a type no Signal can hold",
        "The property '{0}' cannot be bound; a Signal cannot hold a reference, a ref struct or a pointer");

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var properties = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeName,
            static (node, _) => node is PropertyDeclarationSyntax or IndexerDeclarationSyntax,
            static (attributeContext, _) => PropertyModel.From(attributeContext));

        context.RegisterSourceOutput(properties, static (output, model) => Emit(output, model));
    }

    /// <summary>Creates the descriptor of an error of the Binding generator.</summary>
    /// <param name="id">The diagnostic ID.</param>
    /// <param name="title">The title.</param>
    /// <param name="message">The message, where <c>{0}</c> is the property.</param>
    /// <returns>The descriptor.</returns>
    private static DiagnosticDescriptor Describe(string id, string title, string message) =>
        new(id, title, message, Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <summary>Reports why a property cannot be bound, or generates its method.</summary>
    /// <param name="output">The context to add sources and diagnostics to.</param>
    /// <param name="model">The property.</param>
    private static void Emit(SourceProductionContext output, PropertyModel model)
    {
        var problem =
            !model.IsInstanceProperty ? NotInstanceProperty
            : !model.IsInPartialType ? NotPartialType
            : !model.HasElement ? NoElement
            : model.IsInMutableStruct ? MutableStruct
            : !model.IsSupportedType ? UnsupportedType
            : model.Accessibility is null ? NotSettable
            : null;

        if (problem is not null)
        {
            output.ReportDiagnostic(Diagnostic.Create(problem, model.Location.ToLocation(), model.DisplayName));
            return;
        }

        output.AddSource($"{model.TypeFullName}.Bind{model.Name}.g.cs", Render(model));
    }

    /// <summary>Renders the part of a type that holds the method of one property.</summary>
    /// <param name="model">The property.</param>
    /// <returns>The C# source.</returns>
    private static string Render(PropertyModel model)
    {
        var source = new StringBuilder();

        source.Append("// <auto-generated/>\n#nullable enable\n\n");

        if (model.Namespace.Length > 0)
            source.Append("namespace ").Append(model.Namespace).Append(";\n\n");

        source
            .Append("partial ").Append(model.TypeKeyword).Append(' ').Append(model.TypeName).Append("\n{\n")
            .Append("    /// <summary>Binds <see cref=\"").Append(model.EscapedName).Append("\"/> to a Signal, which sets it now and after each change.</summary>\n")
            .Append("    /// <param name=\"signal\">The Signal.</param>\n")
            .Append("    /// <returns>The Binding, which ends as <see cref=\"global::Gooey.Element.Bind\"/> describes.</returns>\n")
            .Append("    ").Append(model.Accessibility).Append(" global::System.IDisposable Bind").Append(model.Name)
            .Append("(global::Gooey.Signal<").Append(model.ValueType).Append("> signal) =>\n")
            .Append("        ((global::Gooey.Element)this).Bind(signal, this, static (target, value) => target.")
            .Append(model.EscapedName).Append(" = value);\n")
            .Append("}\n");

        return source.ToString();
    }

    /// <summary>What the generator needs to know about one marked property, comparable by value so the generator stays incremental.</summary>
    /// <param name="Namespace">The namespace of the declaring type, or an empty string for the global namespace.</param>
    /// <param name="TypeName">The name of the declaring type.</param>
    /// <param name="TypeFullName">The name of the declaring type with its namespace.</param>
    /// <param name="TypeKeyword">The keywords that declare the type, such as <c>record struct</c>.</param>
    /// <param name="Name">The name of the property.</param>
    /// <param name="EscapedName">The name of the property as C# code refers to it.</param>
    /// <param name="DisplayName">The name of the property with its type, for diagnostics.</param>
    /// <param name="ValueType">The fully qualified type of the property.</param>
    /// <param name="Accessibility">The keywords of the set accessor's accessibility, or <see langword="null"/> when nothing can set the property after construction.</param>
    /// <param name="IsInstanceProperty"><see langword="true"/> when the property is not static, an indexer or an explicit interface implementation.</param>
    /// <param name="IsInPartialType"><see langword="true"/> when the declaring type is a top-level, non-generic partial class or struct.</param>
    /// <param name="HasElement"><see langword="true"/> when the declaring type converts implicitly to an Element.</param>
    /// <param name="IsInMutableStruct"><see langword="true"/> when the declaring type is a struct that is not readonly.</param>
    /// <param name="IsSupportedType"><see langword="true"/> when a Signal can hold the type of the property.</param>
    /// <param name="Location">Where the property is named.</param>
    private sealed record PropertyModel(
        string Namespace,
        string TypeName,
        string TypeFullName,
        string TypeKeyword,
        string Name,
        string EscapedName,
        string DisplayName,
        string ValueType,
        string? Accessibility,
        bool IsInstanceProperty,
        bool IsInPartialType,
        bool HasElement,
        bool IsInMutableStruct,
        bool IsSupportedType,
        LocationInfo Location)
    {
        /// <summary>Reads a property from the attribute that marks it.</summary>
        /// <param name="context">The attribute and the property it marks.</param>
        /// <returns>The property.</returns>
        public static PropertyModel From(GeneratorAttributeSyntaxContext context)
        {
            var property = (IPropertySymbol)context.TargetSymbol;
            var type = property.ContainingType;
            var compilation = (CSharpCompilation)context.SemanticModel.Compilation;

            var isPartialType = type.TypeKind is TypeKind.Class or TypeKind.Struct
                && type.ContainingType is null
                && type.TypeParameters.Length == 0
                && type.DeclaringSyntaxReferences.Any(static reference =>
                    reference.GetSyntax() is TypeDeclarationSyntax declaration
                    && declaration.Modifiers.Any(SyntaxKind.PartialKeyword)
                    && !declaration.Modifiers.Any(static modifier => modifier.Text == "file"));

            var element = compilation.GetTypeByMetadataName("Gooey.Element");
            var hasElement = element is not null && compilation.ClassifyConversion(type, element) is { IsImplicit: true, IsUserDefined: true };

            var keyword = (type.IsRecord, type.IsValueType) switch
            {
                (true, true) => "record struct",
                (true, false) => "record",
                (false, true) => "struct",
                _ => "class",
            };

            var setter = property.SetMethod;
            var accessibility = setter is null || setter.IsInitOnly ? null : SyntaxFacts.GetText(setter.DeclaredAccessibility);

            var ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
            var escaped = SyntaxFacts.GetKeywordKind(property.Name) == SyntaxKind.None ? property.Name : "@" + property.Name;

            return new(
                ns,
                type.Name,
                ns.Length > 0 ? $"{ns}.{type.Name}" : type.Name,
                keyword,
                property.Name,
                escaped,
                $"{type.Name}.{property.Name}",
                property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
                    SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier)),
                accessibility,
                !property.IsStatic && !property.IsIndexer && property.ExplicitInterfaceImplementations.Length == 0,
                isPartialType,
                hasElement,
                type.IsValueType && !type.IsReadOnly,
                !property.ReturnsByRef && !property.ReturnsByRefReadonly && !property.Type.IsRefLikeType
                    && property.Type.TypeKind is not (TypeKind.Pointer or TypeKind.FunctionPointer),
                LocationInfo.From(property.Locations[0]));
        }
    }
}
