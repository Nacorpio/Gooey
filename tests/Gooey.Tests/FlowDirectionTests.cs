using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Tests that a flow direction mirrors what layouts place in a subtree. The expected rectangles of the flex layouts are
/// what CSS gives the same input with <c>direction: rtl</c> and logical margins and paddings, checked against headless
/// Chrome, with each edge rounded to a whole pixel.
/// </summary>
public sealed class FlowDirectionTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>Checks that a mirrored flex layout starts its row at the other edge, with its paddings and margins mirrored too.</summary>
    [Test]
    public async Task A_mirrored_row_mirrors_its_children_paddings_and_margins()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 300f, 100f, new FlexLayout { Padding = new LayoutInsets(10f, 5f, 20f, 15f), ColumnGap = 4f });
        var first = Child(row, 50f);
        var second = Child(row);
        first.SetLayoutValue(FlexLayout.Margin, new LayoutInsets(4f, 1f, 7f, 3f));
        second.SetLayoutValue(FlexLayout.Margin, new LayoutInsets(6f, 0f, 0f, 0f));
        second.SetLayoutValue(FlexLayout.Grow, 1f);

        row.FlowDirection = FlowDirection.Mirrored;

        await Assert.That(Places(first, second)).IsEqualTo(Format(new(236f, 6f, 50f, 76f), new(20f, 5f, 199f, 80f)));
    }

    /// <summary>Checks that across a mirrored column, start is the right edge.</summary>
    [Test]
    public async Task A_mirrored_column_aligns_start_and_end_on_the_other_edges()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var column = Container(headless, 100f, 60f, new FlexLayout { Axis = LayoutAxis.Vertical, Alignment = LayoutAlignment.Start });
        Element[] children = [Child(column, 30f, 20f), Child(column, 40f, 20f), Child(column, 24f, 20f)];
        children[1].SetLayoutValue(FlexLayout.SelfAlignment, LayoutAlignment.End);
        children[2].SetLayoutValue(FlexLayout.SelfAlignment, LayoutAlignment.Center);

        column.FlowDirection = FlowDirection.Mirrored;

        await Assert.That(Places(children)).IsEqualTo(Format(new(70f, 0f, 30f, 20f), new(0f, 20f, 40f, 20f), new(38f, 40f, 24f, 20f)));
    }

    /// <summary>Checks that mirrored lines still fill from the top, and that rounded shares leave no seam when mirrored.</summary>
    [Test]
    public async Task A_mirrored_wrapping_row_and_rounded_shares_mirror_exactly()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.FlowDirection = FlowDirection.Mirrored;
        var wrapping = Container(headless, 100f, 0f, new FlexLayout { Wrap = true, ColumnGap = 5f, Justification = LayoutDistribution.SpaceBetween });
        Element[] tiles = [Child(wrapping, 60f, 10f), Child(wrapping, 30f, 10f), Child(wrapping, 70f, 10f)];
        var shared = Container(headless, 100f, 10f, new FlexLayout());
        Element[] thirds = [Child(shared), Child(shared), Child(shared)];
        foreach (var third in thirds)
        {
            third.SetLayoutValue(FlexLayout.Basis, 0f);
            third.SetLayoutValue(FlexLayout.Grow, 1f);
        }

        await Assert.That(Places(tiles)).IsEqualTo(Format(new(40f, 0f, 60f, 10f), new(0f, 0f, 30f, 10f), new(30f, 10f, 70f, 10f)));
        await Assert.That(Places(thirds)).IsEqualTo(Format(new(67f, 0f, 33f, 10f), new(33f, 0f, 34f, 10f), new(0f, 0f, 33f, 10f)));
    }

    /// <summary>Checks that a subtree with a direction of its own keeps it inside a mirrored one, and that others inherit.</summary>
    [Test]
    public async Task A_subtree_inherits_the_flow_direction_until_one_gives_its_own()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 20f, new FlexLayout());
        var island = Child(row, 60f);
        island.Layout = new FlexLayout();
        island.FlowDirection = FlowDirection.Standard;
        var first = Child(island, 10f);
        var nested = Child(island, 30f);
        nested.Layout = new FlexLayout();
        var deep = Child(nested, 5f);
        var after = Child(row, 10f);

        row.FlowDirection = FlowDirection.Mirrored;
        var kept = Places(island, first, nested, deep, after);
        island.FlowDirection = FlowDirection.Inherited;

        await Assert.That(kept).IsEqualTo(Format(new(40f, 0f, 60f, 20f), new(0f, 0f, 10f, 20f), new(10f, 0f, 30f, 20f), new(0f, 0f, 5f, 20f), new(30f, 0f, 10f, 20f)));
        await Assert.That(Places(island, first, nested, deep, after))
            .IsEqualTo(Format(new(40f, 0f, 60f, 20f), new(50f, 0f, 10f, 20f), new(20f, 0f, 30f, 20f), new(25f, 0f, 5f, 20f), new(30f, 0f, 10f, 20f)));
    }

    /// <summary>Checks that the window's direction reaches Elements added later and layouts of any kind, and follows a resize.</summary>
    [Test]
    public async Task The_direction_of_the_window_mirrors_any_layout_and_follows_a_resize()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        headless.Window.FlowDirection = FlowDirection.Mirrored;
        headless.Window.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        var bar = headless.Window.AddBox(new Rect(0f, 0f, 50f, 10f), Color.Black);
        var masonry = headless.Window.AddBox(new Rect(0f, 0f, 210f, 0f), Color.White);
        masonry.Layout = new MasonryLayout(2, 10f);
        var tile = masonry.AddBox(new Rect(0f, 0f, 0f, 20f), Color.Black);
        headless.RenderFrames();
        var before = (bar.LayoutBounds, tile.LayoutBounds);

        headless.Window.Resize(new PixelSize(400, 300));
        headless.RenderFrames();

        await Assert.That(before).IsEqualTo((new Rect(750f, 0f, 50f, 10f), new Rect(110f, 0f, 100f, 20f)));
        await Assert.That(bar.LayoutBounds).IsEqualTo(new Rect(350f, 0f, 50f, 10f));
        await Assert.That(gpu.LastFrame.Quads.Span[0].Bounds).IsEqualTo(new Rect(350f, 0f, 50f, 10f));
        await Assert.That(tile.WindowPosition).IsEqualTo(new Point(300f, 10f));
    }

    /// <summary>Checks that a position an app gave under a parent without a layout is not mirrored.</summary>
    [Test]
    public async Task Positions_given_without_a_layout_are_not_mirrored()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var panel = headless.Window.AddBox(new Rect(10f, 10f, 100f, 100f), Color.White);
        var child = panel.AddBox(new Rect(5f, 6f, 10f, 10f), Color.Black);

        headless.Window.FlowDirection = FlowDirection.Mirrored;

        await Assert.That((panel.LayoutBounds, child.LayoutBounds)).IsEqualTo((new Rect(10f, 10f, 100f, 100f), new Rect(5f, 6f, 10f, 10f)));
    }

    /// <summary>Checks that a new direction presents a frame and says why layout ran, and that one that changes nothing presents none.</summary>
    [Test]
    public async Task Only_a_direction_that_moves_something_presents_a_frame()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 20f, new FlexLayout());
        Child(row, 10f);
        var plain = headless.Window.AddBox(new Rect(0f, 100f, 10f, 10f), Color.Black);
        headless.RenderFrames();
        using var log = InvalidationCauseLog.Start(64);

        plain.FlowDirection = FlowDirection.Mirrored;
        row.FlowDirection = FlowDirection.Standard;
        headless.RenderFrames();
        var unmoved = headless.Timeline.FramesPresented;
        row.FlowDirection = FlowDirection.Mirrored;
        headless.RenderFrames();

        var causes = log.ToArray().Where(cause => cause.WindowId == headless.Window.Id).Select(static cause => $"{cause.Reason} {cause.Element}");
        await Assert.That(unmoved).IsEqualTo(1);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(string.Join(", ", causes)).IsEqualTo($"{InvalidationReason.FlowDirectionChanged} {row.Id}");
        await Assert.That(row.FlowDirection).IsEqualTo(FlowDirection.Mirrored);
    }

    /// <summary>Checks that an Element that reuses the storage of a removed one inherits the direction again.</summary>
    [Test]
    public async Task A_new_element_does_not_keep_the_direction_of_a_removed_one()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        Element first = Container(headless, 100f, 20f, new FlexLayout());
        first.FlowDirection = FlowDirection.Mirrored;
        first.Remove();

        var second = Container(headless, 100f, 20f, new FlexLayout());
        var child = Child(second, 10f);

        await Assert.That(second.FlowDirection).IsEqualTo(FlowDirection.Inherited);
        await Assert.That(child.LayoutBounds.X).IsEqualTo(0f);
    }

    /// <summary>Checks that a direction that is not defined is refused.</summary>
    [Test]
    public async Task A_direction_that_is_not_defined_is_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);

        await Assert.That(() => headless.Window.FlowDirection = (FlowDirection)7).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that no public type, member or enum value of the core that layout or Elements offer is named after a side of the screen (ADR-0019).</summary>
    [Test]
    public async Task No_public_member_of_layout_says_left_or_right()
    {
        var core = MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "Gooey.dll"));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(static path => Path.GetFileName(path) != "Gooey.dll")
            .Select(static path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create("Reader", references: [.. references, core]);
        var assembly = (IAssemblySymbol)compilation.GetAssemblyOrModuleSymbol(core)!;

        var types = assembly.GetTypeByMetadataName("Gooey.Element")!.ContainingNamespace.GetTypeMembers()
            .Where(static type => type.DeclaredAccessibility == Accessibility.Public)
            .Where(static type => type.Name.Contains("Layout", StringComparison.Ordinal) || type.Name is "FlowDirection" or "Element" or "Window" or "Box")
            .ToArray();
        var named = types
            .SelectMany(static type => type.GetMembers().Where(static member => member.DeclaredAccessibility == Accessibility.Public).Select(member => $"{type.Name}.{member.Name}"))
            .Where(static name => name.Contains("Left", StringComparison.OrdinalIgnoreCase) || name.Contains("Right", StringComparison.OrdinalIgnoreCase));

        await Assert.That(types.Length).IsGreaterThan(10);
        await Assert.That(string.Join(", ", named)).IsEqualTo("");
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
}
