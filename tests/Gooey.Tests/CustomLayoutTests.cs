using System.Runtime.CompilerServices;
using Gooey;
using Gooey.Rendering;
using Gooey.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>Tests that a project outside the core writes layouts of its own with the same power as the built-in ones.</summary>
public sealed class CustomLayoutTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>Checks that a layout of the test project places children by a value each of them sets.</summary>
    [Test]
    public async Task A_layout_of_the_test_project_places_children_by_their_own_values()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 210f, 0f), Color.White);
        panel.Layout = new MasonryLayout(2, 10f);

        panel.AddBox(new Rect(0f, 0f, 0f, 50f), Color.Black);
        panel.AddBox(new Rect(0f, 0f, 0f, 20f), Color.Black);
        panel.AddBox(new Rect(0f, 0f, 0f, 15f), Color.Black);
        Element wide = panel.AddBox(new Rect(0f, 0f, 0f, 5f), Color.Black);
        wide.SetLayoutValue(MasonryLayout.Span, 2);
        headless.RenderFrames();

        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(
            new Rect(0f, 0f, 210f, 65f),
            new Rect(0f, 0f, 100f, 50f),
            new Rect(110f, 0f, 100f, 20f),
            new Rect(110f, 30f, 100f, 15f),
            new Rect(0f, 60f, 210f, 5f)));
        await Assert.That(wide.GetLayoutValue(MasonryLayout.Span)).IsEqualTo(2);
    }

    /// <summary>Checks that changing a value a layout reads lays out again, and that setting the value it has presents no frame.</summary>
    [Test]
    public async Task Changing_a_layout_value_lays_out_the_parent_again()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var row = headless.Window.AddBox(new Rect(0f, 0f, 200f, 0f), Color.White);
        row.Layout = new MasonryLayout(2, 0f);
        Element child = row.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        headless.RenderFrames();

        row.Layout = new MasonryLayout(2, 0f);
        child.SetLayoutValue(MasonryLayout.Span, 1);
        headless.RenderFrames();
        var unchanged = headless.Timeline.FramesPresented;
        child.SetLayoutValue(MasonryLayout.Span, 2);
        headless.RenderFrames();

        await Assert.That(unchanged).IsEqualTo(1);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(child.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 200f, 10f));
    }

    /// <summary>Checks that a removed Element takes its layout values with it, so the Element that reuses its storage has none.</summary>
    [Test]
    public async Task A_new_element_starts_without_the_layout_values_of_a_removed_one()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        Element first = headless.Window.AddBox(new Rect(0f, 0f, 1f, 1f), Color.Black);
        first.SetLayoutValue(MasonryLayout.Span, 3);
        first.Remove();

        Element second = headless.Window.AddBox(new Rect(0f, 0f, 1f, 1f), Color.Black);

        await Assert.That(second.GetLayoutValue(MasonryLayout.Span)).IsEqualTo(1);
    }

    /// <summary>Checks that the source of the built-in stack compiles outside the core, which it can only when it uses the public API alone.</summary>
    [Test]
    public async Task The_built_in_stack_uses_only_the_public_api()
    {
        var core = Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", "src", "Gooey");
        var usings = CSharpSyntaxTree.ParseText("global using System;");
        var source = CSharpSyntaxTree.ParseText(await File.ReadAllTextAsync(Path.Combine(core, "StackLayout.cs")), CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(static path => MetadataReference.CreateFromFile(path));

        var compilation = CSharpCompilation.Create(
            "Extension",
            [usings.WithRootAndOptions(usings.GetRoot(), source.Options), source],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var errors = compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Select(static diagnostic => diagnostic.ToString());

        await Assert.That(string.Join(Environment.NewLine, errors)).IsEqualTo("");
    }

    /// <summary>Helper: gets the path of this source file.</summary>
    /// <param name="path">Filled in by the compiler.</param>
    /// <returns>The path.</returns>
    private static string ThisFile([CallerFilePath] string path = "") => path;

    /// <summary>Helper: writes the quads of a frame as text, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The rectangles.</returns>
    private static string Quads(FramePacket frame) => Format([.. frame.Quads.ToArray().Select(static quad => quad.Bounds)]);

    /// <summary>Helper: writes rectangles as text, in the order given.</summary>
    /// <param name="rectangles">The rectangles.</param>
    /// <returns>The text.</returns>
    private static string Format(params Rect[] rectangles) => string.Join("; ", rectangles);
}
