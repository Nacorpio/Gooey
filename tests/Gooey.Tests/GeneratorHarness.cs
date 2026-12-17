using System.Collections.Immutable;
using Gooey.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>Runs the generators on a source text, the way the compiler runs it in an app.</summary>
public static class GeneratorHarness
{
    /// <summary>The assemblies a test source may use: the runtime, the core package and the built-in Components.</summary>
    private static readonly ImmutableArray<MetadataReference> _references = LoadReferences();

    /// <summary>Runs the generators on one source file.</summary>
    /// <param name="source">The C# source of the app.</param>
    /// <param name="documentationMode">How the compiler reads documentation comments. The default is <see cref="DocumentationMode.Parse"/>, as in an app that generates a documentation file.</param>
    /// <returns>The generated sources, keyed by hint name, the generators' diagnostics, and the compiler's errors on the generated compilation.</returns>
    public static GeneratorResult Run(string source, DocumentationMode documentationMode = DocumentationMode.Parse)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest, documentationMode);
        var compilation = CSharpCompilation.Create(
            "App",
            [CSharpSyntaxTree.ParseText(source, parseOptions)],
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create([new CommandGenerator().AsSourceGenerator(), new BindingGenerator().AsSourceGenerator()], parseOptions: parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

        var generated = driver.GetRunResult().GeneratedTrees
            .ToDictionary(static tree => Path.GetFileName(tree.FilePath), static tree => tree.GetText().ToString());

        var errors = output.GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToList();

        return new(generated, diagnostics, errors);
    }

    /// <summary>Loads the runtime assemblies and the core package from the test host.</summary>
    /// <returns>The references.</returns>
    private static ImmutableArray<MetadataReference> LoadReferences()
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);

        return
        [
            .. paths
                .Where(static path => Path.GetFileName(path) is var name
                    && (name.StartsWith("System.", StringComparison.Ordinal)
                        || name is "mscorlib.dll" or "netstandard.dll" or "Gooey.dll" or "Gooey.Components.dll"))
                .Select(static path => MetadataReference.CreateFromFile(path)),
        ];
    }
}

/// <summary>What the generators produced for one source.</summary>
/// <param name="Sources">The generated sources, keyed by file name.</param>
/// <param name="Diagnostics">The diagnostics the generators reported.</param>
/// <param name="CompilationErrors">The compiler errors of the app together with the generated sources.</param>
public sealed record GeneratorResult(
    IReadOnlyDictionary<string, string> Sources,
    ImmutableArray<Diagnostic> Diagnostics,
    IReadOnlyList<Diagnostic> CompilationErrors);
