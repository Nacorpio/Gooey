using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that Elements nest inside each other, draw in tree order and can be removed with their subtrees.</summary>
public sealed class ElementTreeTests
{
    /// <summary>The font of the Texts the tests add.</summary>
    private static readonly Font _font = new("Segoe UI", 16f);

    /// <summary>Checks that a parent draws before its children, and earlier siblings before later ones, whatever order they were added in.</summary>
    [Test]
    public async Task Elements_draw_in_tree_order()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        var first = headless.Window.AddBox(At(1f), Color.Black);
        headless.Window.AddBox(At(2f), Color.Black);
        var child = first.AddBox(At(3f), Color.Black);
        child.AddBox(At(4f), Color.Black);
        first.AddBox(At(5f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("1,3,4,5,2");
    }

    /// <summary>Checks that a Glyph Run is layered after exactly the quads that come before its Text in tree order.</summary>
    [Test]
    public async Task A_nested_text_draws_between_the_boxes_around_it()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        var parent = headless.Window.AddBox(At(1f), Color.Black);
        headless.Window.AddBox(At(2f), Color.Black);
        parent.AddText(new Point(0f, 0f), "Hello", _font, Color.Black);
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.GlyphRuns.Span[0].QuadIndex).IsEqualTo(1);
    }

    /// <summary>Checks that a Text can hold child Elements.</summary>
    [Test]
    public async Task A_text_can_have_children()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        var text = headless.Window.AddText(new Point(0f, 0f), "Hello", _font, Color.Black);
        text.AddBox(At(1f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("1");
        await Assert.That(gpu.LastFrame.GlyphRuns.Span[0].QuadIndex).IsEqualTo(0);
    }

    /// <summary>Checks that removing an Element removes its whole subtree and nothing else.</summary>
    [Test]
    public async Task Removing_an_element_removes_its_subtree()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        headless.Window.AddBox(At(1f), Color.Black);
        var middle = headless.Window.AddBox(At(2f), Color.Black);
        headless.Window.AddBox(At(3f), Color.Black);
        var child = middle.AddBox(At(4f), Color.Black);
        child.AddText(new Point(0f, 0f), "Hello", _font, Color.Black);
        middle.AddBox(At(5f), Color.Black);
        headless.RenderFrames();

        middle.Remove();
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("1,3");
        await Assert.That(gpu.LastFrame.GlyphRuns.Length).IsEqualTo(0);
        await Assert.That(gpu.LastFrame.Glyphs.Length).IsEqualTo(0);
    }

    /// <summary>Checks that removing the first, a middle or the last child keeps the others in order.</summary>
    /// <param name="removed">The index of the removed child.</param>
    /// <param name="expected">The positions left, including one child added after the removal.</param>
    [Test]
    [Arguments(0, "2,3,9")]
    [Arguments(1, "1,3,9")]
    [Arguments(2, "1,2,9")]
    public async Task Removing_a_child_keeps_its_siblings_in_order(int removed, string expected)
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var parent = headless.Window.AddText(new Point(0f, 0f), "", _font, Color.Black);
        Box[] children = [parent.AddBox(At(1f), Color.Black), parent.AddBox(At(2f), Color.Black), parent.AddBox(At(3f), Color.Black)];

        children[removed].Remove();
        parent.AddBox(At(9f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo(expected);
    }

    /// <summary>Checks that any number of additions and removals before a frame present one frame.</summary>
    [Test]
    public async Task Adding_and_removing_present_one_frame()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var box = headless.Window.AddBox(At(1f), Color.Black);
        headless.RenderFrames();

        box.AddBox(At(2f), Color.Black);
        box.Remove();
        headless.Window.AddBox(At(3f), Color.Black);
        headless.RenderFrames();
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that a handle to a removed Element, or to an Element below it, refuses every use.</summary>
    [Test]
    public async Task A_removed_element_refuses_every_use()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var box = headless.Window.AddBox(At(1f), Color.Black);
        var text = box.AddText(new Point(0f, 0f), "Hello", _font, Color.Black);
        Element element = box;

        box.Remove();

        await Assert.That(() => box.Fill).Throws<InvalidOperationException>().WithMessageContaining("removed");
        await Assert.That(() => box.Fill = Color.White).Throws<InvalidOperationException>();
        await Assert.That(() => box.AddBox(At(2f), Color.Black)).Throws<InvalidOperationException>();
        await Assert.That(() => box.Remove()).Throws<InvalidOperationException>();
        await Assert.That(() => element.AddBox(At(2f), Color.Black)).Throws<InvalidOperationException>();
        await Assert.That(() => text.Content).Throws<InvalidOperationException>();
        await Assert.That(() => text.Content = "Hello").Throws<InvalidOperationException>();
        await Assert.That(() => text.Font = _font).Throws<InvalidOperationException>();
        await Assert.That(() => text.Origin).Throws<InvalidOperationException>();
        await Assert.That(() => text.Bounds).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that a handle to a removed Element never reaches the Element that reuses its storage.</summary>
    [Test]
    public async Task A_stale_handle_never_changes_the_element_that_reuses_its_storage()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var stale = headless.Window.AddBox(At(1f), Color.Black);
        stale.Remove();

        var fresh = headless.Window.AddBox(At(2f), Color.Black);

        await Assert.That(stale == fresh).IsFalse();
        await Assert.That(() => stale.Fill = Color.White).Throws<InvalidOperationException>();
        await Assert.That(fresh.Fill).IsEqualTo(Color.Black);
    }

    /// <summary>Checks that adding and removing over and over reuses storage, so it stops allocating once the store has grown.</summary>
    [Test]
    public async Task Adding_and_removing_over_and_over_allocates_nothing()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var parent = headless.Window.AddBox(At(0f), Color.Black);
        AddAndRemove(parent, 1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        AddAndRemove(parent, 10_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Checks that frames after additions and removals allocate nothing on either thread.</summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task Frames_after_additions_and_removals_allocate_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        var parent = headless.Window.AddBox(At(0f), Color.Black);
        var removed = parent.AddBox(At(1f), Color.Black);
        removed.AddText(new Point(0f, 0f), "Hello", _font, Color.Black);
        parent.AddText(new Point(0f, 20f), "world", _font, Color.Black);
        headless.RenderFrames();
        removed.Remove();
        parent.AddBox(At(2f), Color.Black);
        headless.RenderFrames();

        for (var i = 1; i <= 10; i++)
        {
            parent.Fill = new Color(i / 10f, 0f, 0f);
            headless.RenderFrames();
        }

        var frames = new FrameRecord[16];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(count - 5, 5).ToArray();

        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: adds a Box with a child to a parent and removes both again, a number of times.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="times">The number of times.</param>
    private static void AddAndRemove(Box parent, int times)
    {
        for (var i = 0; i < times; i++)
        {
            var box = parent.AddBox(At(1f), Color.Black);
            box.AddBox(At(2f), Color.Black);
            box.Remove();
        }
    }

    /// <summary>Helper: gets a one-pixel rectangle that a test recognizes by its horizontal position.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect At(float x) => new(x, 0f, 1f, 1f);

    /// <summary>Helper: lists the horizontal positions of a frame's quads, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The positions, separated by commas.</returns>
    private static string Positions(FramePacket frame) => string.Join(',', frame.Quads.ToArray().Select(static quad => quad.Bounds.X));
}
