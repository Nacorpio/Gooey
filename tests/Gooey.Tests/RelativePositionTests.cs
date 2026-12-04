using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that Elements are placed from the top-left corner of their parent, and that moving a parent moves its subtree.</summary>
public sealed class RelativePositionTests
{
    /// <summary>The size of the windows of these tests, wide and tall enough that distant changes stay separate regions.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>The font of the Texts of these tests.</summary>
    private static readonly Font _font = new("Segoe UI", 16f);

    /// <summary>Checks that a Box is placed from the top-left corner of the Box it is in, and a Box of the window from the client area.</summary>
    [Test]
    public async Task A_box_is_placed_from_the_top_left_corner_of_its_parent()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);

        var parent = headless.Window.AddBox(new Rect(10f, 20f, 100f, 100f), Color.White);
        var child = parent.AddBox(new Rect(1f, 2f, 30f, 30f), Color.Black);
        child.AddBox(new Rect(3f, -4f, 5f, 6f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(new Rect(10f, 20f, 100f, 100f), new Rect(11f, 22f, 30f, 30f), new Rect(14f, 18f, 5f, 6f)));
        await Assert.That(child.Bounds).IsEqualTo(new Rect(1f, 2f, 30f, 30f));
    }

    /// <summary>Checks that a Text is placed from its parent, and that the children of a Text are placed from the Text.</summary>
    [Test]
    public async Task A_text_and_its_children_are_placed_from_their_parents()
    {
        var nested = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(nested, _size);
        var flat = new RecordingGpuBackend();
        using var reference = new HeadlessWindow(flat, _size);
        var box = headless.Window.AddBox(new Rect(100f, 50f, 200f, 100f), Color.White);

        var text = box.AddText(new Point(8f, 4f), "Hello", _font, Color.Black);
        text.AddText(new Point(0f, 30f), "world", _font, Color.Black);
        text.AddBox(new Rect(2f, 3f, 4f, 5f), Color.Black);
        reference.Window.AddText(new Point(108f, 54f), "Hello", _font, Color.Black);
        reference.Window.AddText(new Point(108f, 84f), "world", _font, Color.Black);
        headless.RenderFrames();
        reference.RenderFrames();

        await Assert.That(Glyphs(nested.LastFrame)).IsEqualTo(Glyphs(flat.LastFrame));
        await Assert.That(nested.LastFrame.Quads.Span[1].Bounds).IsEqualTo(new Rect(110f, 57f, 4f, 5f));
        await Assert.That(text.Origin).IsEqualTo(new Point(8f, 4f));
        await Assert.That(new Point(text.Bounds.X, text.Bounds.Y)).IsEqualTo(new Point(8f, 4f));
    }

    /// <summary>Checks that the Elements of a mounted Component and of a Signal Collection are placed from the Element they are mounted in.</summary>
    [Test]
    public async Task Mounted_components_are_placed_from_the_element_they_are_mounted_in()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var items = new SignalCollection<float> { 20f, 40f };
        var panel = headless.Window.AddBox(new Rect(100f, 200f, 300f, 300f), Color.White);

        panel.Mount(Square, new Rect(5f, 6f, 7f, 8f));
        panel.MountEach(items, static (setup, y) => setup.AddBox(new Rect(1f, y, 2f, 2f), Color.Black));
        headless.RenderFrames();

        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(
            new Rect(100f, 200f, 300f, 300f),
            new Rect(105f, 206f, 7f, 8f),
            new Rect(101f, 220f, 2f, 2f),
            new Rect(101f, 240f, 2f, 2f)));
    }

    /// <summary>Checks that moving a Box moves everything below it on screen.</summary>
    [Test]
    public async Task Moving_a_parent_moves_its_whole_subtree()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var parent = headless.Window.AddBox(new Rect(10f, 10f, 100f, 100f), Color.White);
        var child = parent.AddBox(new Rect(5f, 5f, 20f, 20f), Color.Black);
        child.AddBox(new Rect(2f, 2f, 4f, 4f), Color.Black);
        headless.RenderFrames();

        parent.Bounds = parent.Bounds with { X = 210f, Y = 310f };
        headless.RenderFrames();

        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(new Rect(210f, 310f, 100f, 100f), new Rect(215f, 315f, 20f, 20f), new Rect(217f, 317f, 4f, 4f)));
        await Assert.That(child.Bounds).IsEqualTo(new Rect(5f, 5f, 20f, 20f));
    }

    /// <summary>Checks that moving a parent runs no Component again and shapes no Text again, while the Texts below it move.</summary>
    [Test]
    public async Task Moving_a_parent_runs_no_component_again_and_shapes_no_text_again()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var runs = new List<string>();
        var parent = headless.Window.AddBox(new Rect(10f, 10f, 200f, 100f), Color.White);
        parent.Mount(Labeled, runs);
        headless.RenderFrames();
        var before = gpu.LastFrame.Glyphs.ToArray();

        parent.Bounds = parent.Bounds with { X = 60f, Y = 110f };
        headless.RenderFrames();
        var after = gpu.LastFrame.Glyphs.ToArray();

        await Assert.That(runs.Count).IsEqualTo(1);
        await Assert.That(headless.Timeline.TryGetLatest(out var frame)).IsTrue();
        await Assert.That(frame.ShapedTextElements).IsEqualTo(0);
        await Assert.That(string.Join("; ", after)).IsEqualTo(string.Join("; ", before.Select(static glyph => new Glyph(glyph.Id, glyph.X + 50f, glyph.Y + 100f))));
    }

    /// <summary>Checks that moving a parent damages where each Element of its subtree was and is, and nothing else.</summary>
    [Test]
    public async Task Moving_a_parent_damages_where_its_subtree_was_and_where_it_is()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        headless.Window.AddBox(new Rect(600f, 200f, 20f, 20f), Color.Black);
        var parent = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        parent.AddBox(new Rect(300f, 0f, 10f, 10f), Color.Black);
        headless.RenderFrames();

        parent.Bounds = parent.Bounds with { Y = 400f };
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(
            new PixelRect(9, 9, 22, 22),
            new PixelRect(309, 9, 12, 12),
            new PixelRect(9, 399, 22, 22),
            new PixelRect(309, 399, 12, 12)));
    }

    /// <summary>Checks that moving a parent damages the line a Text below it drew and the line it draws now.</summary>
    [Test]
    public async Task Moving_a_parent_damages_the_old_and_new_lines_of_its_texts()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var parent = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        parent.AddText(new Point(300f, 0f), "Hello", _font, Color.Black);
        headless.RenderFrames();
        var before = gpu.LastFrame.GlyphRuns.Span[0].Bounds;

        parent.Bounds = parent.Bounds with { Y = 400f };
        headless.RenderFrames();
        var after = gpu.LastFrame.GlyphRuns.Span[0].Bounds;

        await Assert.That(after).IsEqualTo(before with { Y = before.Y + 390 });
        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 22, 22), before, new PixelRect(9, 399, 22, 22), after));
    }

    /// <summary>Checks that resizing a parent damages only the parent, since nothing below it moves.</summary>
    [Test]
    public async Task Resizing_a_parent_damages_only_the_parent()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var parent = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        parent.AddBox(new Rect(300f, 0f, 10f, 10f), Color.Black);
        headless.RenderFrames();

        parent.Bounds = parent.Bounds with { Width = 30f };
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Quads.Span[1].Bounds).IsEqualTo(new Rect(310f, 10f, 10f, 10f));
        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 32, 22)));
    }

    /// <summary>Checks that a Group has a position, and that moving it moves and damages what it holds.</summary>
    [Test]
    public async Task Moving_a_group_moves_and_damages_what_it_holds()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var group = headless.Window.AddGroup();
        group.AddGroup().AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        group.Position = new Point(100f, 300f);
        headless.RenderFrames();

        await Assert.That(group.Position).IsEqualTo(new Point(100f, 300f));
        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(new Rect(110f, 310f, 20f, 20f)));
        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 22, 22), new PixelRect(109, 309, 22, 22)));
    }

    /// <summary>Checks that the position of an Element of any kind can be read and set through its Element handle.</summary>
    [Test]
    public async Task The_position_of_a_box_or_text_is_set_through_its_element_handle()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var box = headless.Window.AddBox(new Rect(1f, 2f, 3f, 4f), Color.Black);
        var text = box.AddText(new Point(5f, 6f), "Hello", _font, Color.Black);

        Element first = box;
        Element second = text;
        first.Position = new Point(7f, 8f);
        second.Position = new Point(9f, 10f);

        await Assert.That(box.Bounds).IsEqualTo(new Rect(7f, 8f, 3f, 4f));
        await Assert.That(text.Origin).IsEqualTo(new Point(9f, 10f));
        await Assert.That(second.Position).IsEqualTo(new Point(9f, 10f));
    }

    /// <summary>Checks that setting a new position presents one frame, and setting the position an Element has presents none.</summary>
    [Test]
    public async Task Setting_a_new_position_presents_one_frame()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var group = headless.Window.AddGroup();
        group.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        headless.RenderFrames();

        group.Position = new Point(0f, 0f);
        headless.RenderFrames();
        var unchanged = headless.Timeline.FramesPresented;
        group.Position = new Point(4f, 4f);
        group.Position = new Point(8f, 8f);
        headless.RenderFrames();

        await Assert.That(unchanged).IsEqualTo(1);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that a new Group is at the corner of its parent, even when it reuses the storage of an Element that was elsewhere.</summary>
    [Test]
    public async Task A_new_group_starts_at_the_corner_of_its_parent()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.AddBox(new Rect(40f, 50f, 8f, 8f), Color.Black).Remove();

        var group = headless.Window.AddGroup();

        await Assert.That(group.Position).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Checks that a caller reads where each Element is within the window, at once after a change and before any frame.</summary>
    [Test]
    public async Task A_caller_reads_where_an_element_is_within_the_window()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var parent = headless.Window.AddBox(new Rect(10f, 20f, 100f, 100f), Color.White);
        var group = parent.AddGroup();
        group.Position = new Point(1f, 2f);
        var box = group.Mount(Square, new Rect(3f, 4f, 5f, 5f));
        var text = group.AddText(new Point(30f, 40f), "Hello", _font, Color.Black);
        var inner = text.AddBox(new Rect(100f, 200f, 5f, 5f), Color.Black);
        var added = new[] { parent.WindowPosition, group.WindowPosition, box.WindowPosition, text.WindowPosition, inner.WindowPosition };

        parent.Bounds = parent.Bounds with { X = 500f };

        await Assert.That(string.Join("; ", added)).IsEqualTo(string.Join("; ", new Point[] { new(10f, 20f), new(11f, 22f), new(14f, 26f), new(41f, 62f), new(141f, 262f) }));
        await Assert.That(inner.WindowPosition).IsEqualTo(new Point(631f, 262f));
        await Assert.That(box.Position).IsEqualTo(new Point(3f, 4f));
    }

    /// <summary>Checks that where an Element says it is within the window is exactly where it is drawn, between pixels too.</summary>
    [Test]
    public async Task The_position_within_the_window_is_exactly_where_an_element_is_drawn()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var box = headless.Window.AddBox(new Rect(100.1f, 0.7f, 4f, 4f), Color.Black);
        for (var i = 0; i < 20; i++)
            box = box.AddBox(new Rect(0.1f + (i * 0.013f), 0.3f, 4f, 4f), Color.Black);

        headless.RenderFrames();
        var drawn = gpu.LastFrame.Quads.Span[^1].Bounds;

        await Assert.That(box.WindowPosition).IsEqualTo(new Point(drawn.X, drawn.Y));
        await Assert.That(drawn.X).IsBetween(104.5f, 104.6f);
    }

    /// <summary>Checks that a removed Element refuses to say or change where it is.</summary>
    [Test]
    public async Task A_removed_element_refuses_to_say_where_it_is()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var box = headless.Window.AddBox(new Rect(1f, 2f, 3f, 4f), Color.Black);
        var text = box.AddText(new Point(5f, 6f), "Hello", _font, Color.Black);
        Element element = box;

        box.Remove();

        await Assert.That(() => element.Position).Throws<InvalidOperationException>();
        await Assert.That(() => element.Position = new Point(0f, 0f)).Throws<InvalidOperationException>();
        await Assert.That(() => element.WindowPosition).Throws<InvalidOperationException>();
        await Assert.That(() => box.WindowPosition).Throws<InvalidOperationException>();
        await Assert.That(() => text.WindowPosition).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that moving one subtree of a dense window moves it and allocates nothing on either thread.</summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task Moving_a_subtree_of_a_dense_window_allocates_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        for (var i = 0; i < 300; i++)
            headless.Window.Mount(Card, new Rect(i % 6 * 130f, i / 6 * 12f, 126f, 11f));
        var panel = headless.Window.AddGroup();
        for (var i = 0; i < 20; i++)
            panel.Mount(Card, new Rect(i % 2 * 130f, i / 2 * 12f, 126f, 11f));
        headless.RenderFrames();

        for (var i = 1; i <= 30; i++)
        {
            panel.Position = new Point(200f + (i % 4 * 8f), 100f + (i % 3 * 8f));
            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.Take(count).Skip(14).ToArray();
        var corner = headless.Capture().GetPixel(216 + 3, 100 + 3);

        await Assert.That(count).IsEqualTo(31);
        await Assert.That(corner).IsEqualTo(new Rgba32(0, 0, 0, 255));
        await Assert.That(steady.Sum(static frame => frame.ShapedTextElements)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>A Component of one Box.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="bounds">Where the Box is.</param>
    /// <returns>The Box.</returns>
    private static Element Square(ComponentSetup setup, Rect bounds) => setup.AddBox(bounds, Color.Black);

    /// <summary>A Component of a Box with a Text in it, which notes each run.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="runs">Where each run is noted.</param>
    /// <returns>The Box.</returns>
    private static Element Labeled(ComponentSetup setup, List<string> runs)
    {
        runs.Add("run");
        var box = setup.AddBox(new Rect(4f, 4f, 100f, 40f), Color.White);
        box.AddText(new Point(6f, 8f), "Hello", _font, Color.Black);

        return box;
    }

    /// <summary>A Component of a dense card: a white background, a black dot in its corner and a label.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="bounds">Where the card is.</param>
    /// <returns>The background.</returns>
    private static Element Card(ComponentSetup setup, Rect bounds)
    {
        var card = setup.AddBox(bounds, new Color(0.9f, 0.9f, 0.9f));
        card.AddBox(new Rect(1f, 1f, 6f, 6f), Color.Black);
        card.AddText(new Point(12f, 0f), "Agent run", new Font("Segoe UI", 8f), Color.Black);

        return card;
    }

    /// <summary>Helper: writes the quads of a frame as text, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The rectangles.</returns>
    private static string Quads(FramePacket frame) => Format([.. frame.Quads.ToArray().Select(static quad => quad.Bounds)]);

    /// <summary>Helper: writes rectangles as text, in the order given.</summary>
    /// <param name="rectangles">The rectangles.</param>
    /// <returns>The text.</returns>
    private static string Format(params Rect[] rectangles) => string.Join("; ", rectangles);

    /// <summary>Helper: writes the glyphs of a frame as text, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The glyphs.</returns>
    private static string Glyphs(FramePacket frame) => string.Join("; ", frame.Glyphs.ToArray());

    /// <summary>Helper: gets the damage of the last recorded frame as text.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>The regions, in a stable order.</returns>
    private static string Damage(RecordingGpuBackend gpu) => Format(gpu.LastFrame.Damage.ToArray());

    /// <summary>Helper: writes regions as text, in a stable order, so two sets compare exactly.</summary>
    /// <param name="regions">The regions.</param>
    /// <returns>The text.</returns>
    private static string Format(params PixelRect[] regions) =>
        string.Join("; ", regions.OrderBy(static region => region.Y).ThenBy(static region => region.X));
}
