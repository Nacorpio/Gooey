using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Tests that the C# samples of the guides in <c>docs/humans</c> match the real API: each sample compiles against Gooey,
/// or its fence says <c>csharp sketch</c>.
/// </summary>
/// <remarks>
/// <para>
/// A sample is a statement list, with types and fields beside it. The test puts the statements in a method of a class that
/// declares the names the guide uses without declaring them (<c>window</c>, <c>button</c>, <c>registry</c> and the like),
/// compiles the types as they are, and runs the Command generator over the result, as the compiler does in an app. A sketch
/// shows an idea that has no complete form yet, and is not compiled.
/// </para>
/// </remarks>
public sealed partial class DocumentationSamplesTests
{
    /// <summary>The start of the source: the names the samples use without declaring them, and the helpers they call.</summary>
    private const string Header = """
        using System;
        using System.Collections.Generic;
        using System.Text;
        using Gooey;
        using Gooey.Commands;
        using Gooey.Components;
        using Gooey.Input;

        public sealed record Tool(string Name, string Description, string Schema, CommandRisk Risk);

        public sealed class Tokens { public PartStyle Button { get; } = PartStyle.Create("Button"); }

        public sealed class Connection { public bool IsOnline { get; set; } }

        public sealed class Conversation { public void Send(string? text) { } }

        public sealed class MyScrolling : Behavior { public override void Handle(in InputEvent input, ref InputContext context) { } }

        public sealed partial class SampleContext
        {
            private readonly Window window = null!;
            private readonly Box panel = default;
            private readonly Box button = default;
            private readonly Box box = default;
            private readonly Box field = default;
            private readonly Box glass = default;
            private readonly Box composer = default;
            private readonly Box toolbar = default;
            private readonly Box cut = default;
            private readonly Box copy = default;
            private readonly Box paste = default;
            private readonly Box dialog = default;
            private float offset;
            private float start;
            private readonly Conversation chat = null!;
            private readonly ComponentSetup setup = default!;
            private readonly InputEvent input = default;
            private readonly CommandRegistry registry = null!;
            private readonly List<Tool> tools = null!;
            private readonly string json = "";
            private readonly KeyChord strokesSoFar = KeyChord.Parse("Ctrl+K");
            private readonly Tokens tokens = new();

            private void Log(Element? previous, Element? current) { }

            private void Log(string command, CommandFailureKind kind) { }

            private void Open() { }

            private void Rename() { }

            private void ShowMenu(Point position) { }

            private void WaitForNextStroke() { }
        """;

    /// <summary>Checks that every sample of the input guide that is not a sketch compiles against the real API.</summary>
    [Test]
    public async Task Every_csharp_sample_of_the_input_guide_compiles_or_is_marked_as_a_sketch()
    {
        var failures = Compile(Samples("04-input.md").Where(static sample => !sample.IsSketch));

        await Assert.That(failures).IsEmpty();
    }

    /// <summary>Checks that the guide still has samples to compile, so a change of the fence format cannot make the check vacuous.</summary>
    [Test]
    public async Task The_input_guide_has_samples_that_are_compiled()
    {
        var samples = Samples("04-input.md").ToArray();

        await Assert.That(samples.Count(static sample => !sample.IsSketch)).IsGreaterThan(10);
        await Assert.That(samples.All(static sample => sample.Code.Length > 0)).IsTrue();
    }

    /// <summary>Checks that a sample that does not match the API fails, so the check cannot pass by compiling nothing.</summary>
    [Test]
    public async Task A_sample_that_uses_a_member_that_does_not_exist_fails()
    {
        var sample = new Sample(1, false, "window.DoesNotExist(new Point(1f, 2f));");

        var failures = Compile([sample]);

        await Assert.That(failures).IsNotEmpty();
    }

    /// <summary>Finds the C# samples of a guide.</summary>
    /// <param name="file">The name of the file in <c>docs/humans</c>.</param>
    /// <returns>The samples, in order.</returns>
    private static IEnumerable<Sample> Samples(string file)
    {
        var text = File.ReadAllText(Path.Combine(RepositoryRoot(), "docs", "humans", file));
        foreach (Match match in SampleFence().Matches(text))
        {
            var line = text.AsSpan(0, match.Index).Count('\n') + 1;

            yield return new Sample(line, match.Groups["info"].Value.Contains("sketch"), match.Groups["code"].Value);
        }
    }

    /// <summary>Compiles samples together, so that a sample may use a type that an earlier one declared.</summary>
    /// <param name="samples">The samples.</param>
    /// <returns>A message for each error, or none when they compile.</returns>
    private static List<string> Compile(IEnumerable<Sample> samples)
    {
        var methods = new StringBuilder();
        var types = new StringBuilder();
        var number = 0;
        foreach (var sample in samples)
        {
            var parsed = CSharpSyntaxTree.ParseText(sample.Code, new CSharpParseOptions(LanguageVersion.Latest)).GetCompilationUnitRoot();
            var statements = new StringBuilder();
            var fields = new StringBuilder();
            foreach (var member in parsed.Members)
            {
                // A field written at the top of a sample parses as a local declaration, which cannot be static or readonly, and a public method as a local function.
                if (member is GlobalStatementSyntax { Statement: LocalDeclarationStatementSyntax local } && local.Modifiers.Any(static modifier => modifier.IsKind(SyntaxKind.StaticKeyword)))
                    fields.Append(local.ToFullString());
                else if (member is GlobalStatementSyntax { Statement: LocalFunctionStatementSyntax function } && function.Modifiers.Any(static modifier => modifier.IsKind(SyntaxKind.PublicKeyword)))
                    fields.Append(function.ToFullString());
                else if (member is GlobalStatementSyntax global)
                    statements.Append(global.ToFullString());
                else if (member is FieldDeclarationSyntax field)
                    fields.Append(field.ToFullString());
                else if (member is BaseTypeDeclarationSyntax type)
                    types.Append("#line ").Append(sample.Line).AppendLine(" \"04-input.md\"").Append(type.ToFullString()).AppendLine().AppendLine("#line default");
            }

            methods.Append("#line ").Append(sample.Line).AppendLine(" \"04-input.md\"").Append(fields).AppendLine().Append("private void Run").Append(number++).AppendLine("()").AppendLine("{").Append(statements).AppendLine().AppendLine("}").AppendLine("#line default");
        }

        var source = $"{Header}\n{methods}\n}}\n\n{types}";
        var result = GeneratorHarness.Run(source);

        return [.. result.CompilationErrors.Select(static error => $"{error.Location.GetMappedLineSpan().Path} line {error.Location.GetMappedLineSpan().StartLinePosition.Line + 1} or after: {error.Id} {error.GetMessage()}").Distinct()];
    }

    /// <summary>Finds the root of the repository, which holds <c>Gooey.slnx</c>.</summary>
    /// <returns>The path of the root.</returns>
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Gooey.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new DirectoryNotFoundException("The repository root was not found above the test output.");
    }

    /// <summary>Matches a fenced block of C#, which may carry the word <c>sketch</c> after the language.</summary>
    /// <returns>The regular expression.</returns>
    [GeneratedRegex(@"^```csharp(?<info>[^\n]*)\n(?<code>.*?)^```", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex SampleFence();

    /// <summary>A C# sample of a guide.</summary>
    /// <param name="Line">The line of the guide where the fence starts.</param>
    /// <param name="IsSketch">Whether the fence marks the sample as a sketch.</param>
    /// <param name="Code">The code.</param>
    private sealed record Sample(int Line, bool IsSketch, string Code);
}
