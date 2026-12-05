using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>Tests flex layouts with what they ask of other Elements and layouts through the public protocol.</summary>
public sealed class FlexProtocolTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>The font of the Texts of these tests.</summary>
    private static readonly Font _font = new("Segoe UI", 16f);

    /// <summary>Checks that a change inside a child with a given size moves what depends on the smallest size of its content.</summary>
    [Test]
    public async Task A_change_inside_a_child_of_given_size_changes_how_far_it_shrinks()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 20f, new FlexLayout());
        var holder = Child(row, 200f, 20f);
        holder.Layout = new FlexLayout();
        var inner = holder.AddBox(new Rect(0f, 0f, 80f, 0f), Color.Black);
        ((Element)inner).SetLayoutValue(FlexLayout.Shrink, 0f);
        var other = Child(row, 100f);
        headless.RenderFrames();
        var before = Places(holder, other);

        inner.Bounds = new Rect(0f, 0f, 20f, 0f);
        headless.RenderFrames();

        // Shrinking 200 and 100 into 100 gives 67 and 33, which the content of 80 forbade before.
        await Assert.That(before).IsEqualTo(Format(new(0f, 0f, 80f, 20f), new(80f, 0f, 20f, 20f)));
        await Assert.That(Places(holder, other)).IsEqualTo(Format(new(0f, 0f, 67f, 20f), new(67f, 0f, 33f, 20f)));
    }

    /// <summary>Checks that the smallest size of content reaches through nested layouts.</summary>
    [Test]
    public async Task The_smallest_size_of_content_reaches_through_nested_layouts()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 10f, new FlexLayout());
        var holder = Child(row, 200f);
        holder.Layout = new FlexLayout();
        var middle = Child(holder);
        middle.Layout = new FlexLayout();
        Child(middle, 80f).SetLayoutValue(FlexLayout.Shrink, 0f);
        var other = Child(row, 100f);

        await Assert.That(Places(holder, other)).IsEqualTo(Format(new(0f, 0f, 80f, 10f), new(80f, 0f, 20f, 10f)));
    }

    /// <summary>Checks that a Text that stays on one line keeps the width of that line in a row, and an Image that of its picture, however little room there is.</summary>
    [Test]
    public async Task Texts_and_images_do_not_shrink_below_their_content()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 20f, 0f, new FlexLayout { Alignment = LayoutAlignment.Start });
        var text = row.AddText(default, "A line that needs room", _font, Color.Black);
        text.Wrapping = TextWrapping.SingleLine;
        var image = row.AddImage(default, new Picture(new PixelSize(30, 12), new Rgba32[360]));
        var filler = Child(row, 100f);

        var line = text.Bounds;

        await Assert.That(line.Width).IsGreaterThan(100f);
        await Assert.That(image.LayoutBounds).IsEqualTo(new Rect(line.Width, 0f, 30f, 12f));
        await Assert.That(filler.LayoutBounds.Width).IsEqualTo(0f);
        await Assert.That(row.LayoutBounds.Height).IsEqualTo(line.Height);
    }

    /// <summary>Checks that a stack in a flex row shrinks no further than its content, along its axis and across it.</summary>
    /// <param name="axis">The axis of the stack.</param>
    /// <param name="expected">The width the stack gets.</param>
    [Test]
    [Arguments(LayoutAxis.Horizontal, 64f)]
    [Arguments(LayoutAxis.Vertical, 40f)]
    public async Task A_stack_in_a_row_shrinks_no_further_than_its_content(LayoutAxis axis, float expected)
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 10f, 40f, new FlexLayout());
        var stack = Child(row, 200f);
        stack.Layout = new StackLayout { Axis = axis, Gap = 4f };
        Child(stack, 20f, 10f);
        var wrapping = Child(stack);
        wrapping.Layout = new FlexLayout { Wrap = true };
        Child(wrapping, 40f, 5f);
        Child(wrapping, 30f, 5f);

        // Along the stack: 20 + 4 + 40. Across it: the widest of 20 and 40.
        await Assert.That(stack.LayoutBounds.Width).IsEqualTo(expected);
    }

    /// <summary>Checks that a layout that says nothing about its smallest size is not shrunk below what it measures, and one that fills any width may be shrunk away.</summary>
    [Test]
    public async Task A_layout_without_a_smallest_size_of_its_own_keeps_the_size_it_measures()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 10f, 20f, new FlexLayout());
        var measured = Child(row);
        measured.Layout = new FixedLayout(50f);
        var filling = Child(row, 100f);
        filling.Layout = new MasonryLayout(2, 0f);

        await Assert.That(Places(measured, filling)).IsEqualTo(Format(new(0f, 0f, 50f, 20f), new(50f, 0f, 0f, 20f)));
    }

    /// <summary>Checks that margins may be negative, and that values that are no size count as unset.</summary>
    [Test]
    public async Task Negative_margins_overlap_and_values_that_are_no_size_count_as_unset()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 20f, new FlexLayout());
        Element[] children = [Child(row, 10f), Child(row, 10f), Child(row, 10f)];
        children[0].SetLayoutValue(FlexLayout.Margin, new LayoutInsets(-4f, 0f, 0f, 0f));
        children[1].SetLayoutValue(FlexLayout.Margin, new LayoutInsets(0f, 0f, -4f, float.NaN));
        children[2].SetLayoutValue(FlexLayout.Grow, -1f);
        children[2].SetLayoutValue(FlexLayout.Basis, float.NaN);
        children[2].SetLayoutValue(FlexLayout.MaxWidth, -5f);

        await Assert.That(Places(children)).IsEqualTo(Format(new(-4f, 0f, 10f, 20f), new(6f, 0f, 10f, 20f), new(12f, 0f, 10f, 20f)));
    }

    /// <summary>Checks that gaps and paddings that are negative or not numbers are refused.</summary>
    /// <param name="value">The value.</param>
    [Test]
    [Arguments(-1f)]
    [Arguments(float.NaN)]
    [Arguments(float.PositiveInfinity)]
    public async Task A_gap_or_padding_that_is_no_extent_is_refused(float value)
    {
        await Assert.That(() => new FlexLayout { ColumnGap = value }).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new FlexLayout { RowGap = value }).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new FlexLayout { Padding = new LayoutInsets(0f, 0f, value, 0f) }).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that the source of the flex layout compiles outside the core, which it can only when it uses the public API alone.</summary>
    [Test]
    public async Task The_flex_layout_uses_only_the_public_api()
    {
        var core = Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", "src", "Gooey");
        var usings = CSharpSyntaxTree.ParseText("global using System;");
        var source = CSharpSyntaxTree.ParseText(await File.ReadAllTextAsync(Path.Combine(core, "FlexLayout.cs")), CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview));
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

    /// <summary>
    /// Checks that on a dense window of nested flex layouts neither a steady frame nor one that lays out again, with
    /// rows that wrap, grow, shrink down to their content and change direction, allocates on either thread.
    /// </summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task Laying_out_a_dense_window_of_nested_flex_elements_allocates_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        headless.Window.Layout = new FlexLayout { ColumnGap = 4f };
        var rows = new List<Element>();
        var dots = new List<Box>();
        for (var i = 0; i < 6; i++)
        {
            Element column = headless.Window.AddGroup();
            column.Layout = new FlexLayout { Axis = LayoutAxis.Vertical, RowGap = 1f };
            column.SetLayoutValue(FlexLayout.Grow, 1f);
            column.SetLayoutValue(FlexLayout.Basis, 0f);
            for (var j = 0; j < 50; j++)
            {
                Element row = column.AddBox(default, new Color(0.9f, 0.9f, 0.9f));
                row.Layout = new FlexLayout { ColumnGap = 2f, Alignment = LayoutAlignment.Center, Padding = new LayoutInsets(1f) };
                rows.Add(row);
                dots.Add(row.AddBox(new Rect(0f, 0f, 6f, 6f), Color.Black));
                row.AddText(default, "Agent run", new Font("Segoe UI", 8f), Color.Black);
                Element tags = row.AddGroup();
                tags.Layout = new FlexLayout { Wrap = true, ColumnGap = 1f, Justification = LayoutDistribution.End };
                tags.SetLayoutValue(FlexLayout.Grow, 1f);
                for (var k = 0; k < 3; k++)
                    tags.AddBox(new Rect(0f, 0f, 14f, 2f), Color.Black);
            }
        }

        headless.RenderFrames();
        var turned = rows[3];
        for (var i = 1; i <= 40; i++)
        {
            var dot = dots[7];
            if (i % 4 == 0)
                dot.Fill = i % 8 == 0 ? Color.Black : Color.White;
            else if (i % 4 == 2)
                turned.FlowDirection = i % 8 == 2 ? FlowDirection.Mirrored : FlowDirection.Standard;
            else
                dot.Bounds = new Rect(0f, 0f, 6f + (i % 8), 6f + (i % 8));

            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.Take(count).Skip(24).ToArray();

        await Assert.That(count).IsEqualTo(41);
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: adds a Box with a layout to a window without one, at its top-left corner.</summary>
    /// <param name="headless">The window.</param>
    /// <param name="width">The width, or <c>0</c> for none.</param>
    /// <param name="height">The height, or <c>0</c> for none.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>The Box.</returns>
    private static Element Container(HeadlessWindow headless, float width, float height, ILayout layout)
    {
        Element box = headless.Window.AddBox(new Rect(0f, 0f, width, height), Color.White);
        box.Layout = layout;

        return box;
    }

    /// <summary>Helper: adds a Box to an Element.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="width">The width, or <c>0</c> for none.</param>
    /// <param name="height">The height, or <c>0</c> for none.</param>
    /// <returns>The Box.</returns>
    private static Element Child(Element parent, float width = 0f, float height = 0f) => parent.AddBox(new Rect(0f, 0f, width, height), Color.Black);

    /// <summary>Helper: writes where Elements are as text.</summary>
    /// <param name="elements">The Elements.</param>
    /// <returns>The text.</returns>
    private static string Places(params Element[] elements) => Format([.. elements.Select(static element => element.LayoutBounds)]);

    /// <summary>Helper: writes rectangles as text, in the order given.</summary>
    /// <param name="rectangles">The rectangles.</param>
    /// <returns>The text.</returns>
    private static string Format(params Rect[] rectangles) => string.Join("; ", rectangles);

    /// <summary>Helper: gets the path of this source file.</summary>
    /// <param name="path">Filled in by the compiler.</param>
    /// <returns>The path.</returns>
    private static string ThisFile([CallerFilePath] string path = "") => path;

    /// <summary>A layout that always wants one width.</summary>
    /// <param name="Width">The width.</param>
    private sealed record FixedLayout(float Width) : ILayout
    {
        /// <inheritdoc/>
        public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints) => new(Width, 0f);

        /// <inheritdoc/>
        public void Arrange(LayoutChildren children, LayoutSize size)
        {
        }
    }
}
