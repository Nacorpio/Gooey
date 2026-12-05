using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests how the layout of a window and of its Elements places what they hold.</summary>
public sealed class LayoutTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>The font of the Texts of these tests.</summary>
    private static readonly Font _font = new("Segoe UI", 16f);

    /// <summary>Checks that the layout of the window has the size of the window, and lays out again when the window is resized.</summary>
    [Test]
    public async Task A_resize_of_the_window_lays_out_again()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        headless.Window.Layout = new StackLayout();
        var bar = headless.Window.AddBox(new Rect(0f, 0f, 0f, 48f), Color.Black);
        headless.RenderFrames();
        var before = gpu.LastFrame.Quads.Span[0].Bounds;
        using var log = InvalidationCauseLog.Start(64);

        headless.Window.Resize(new PixelSize(320, 200));
        headless.RenderFrames();

        await Assert.That(before).IsEqualTo(new Rect(0f, 0f, 800f, 48f));
        await Assert.That(gpu.LastFrame.Quads.Span[0].Bounds).IsEqualTo(new Rect(0f, 0f, 320f, 48f));
        await Assert.That(bar.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 320f, 48f));
        await Assert.That(Reasons(log, headless.Window)).Contains("LayoutSizeChanged root");
    }

    /// <summary>Checks that the causes of a change say which Element made layout run, and why.</summary>
    [Test]
    public async Task Invalidation_causes_say_why_layout_ran()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 200f, 200f), Color.White);
        var row = panel.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        using var log = InvalidationCauseLog.Start(64);

        panel.Layout = new StackLayout();
        var added = panel.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        row.Bounds = new Rect(0f, 0f, 0f, 20f);
        ((Element)added).SetLayoutValue(MasonryLayout.Span, 2);

        var reasons = Reasons(log, headless.Window).Where(static reason => reason.StartsWith("Layout", StringComparison.Ordinal));
        await Assert.That(string.Join(", ", reasons)).IsEqualTo(
            $"LayoutChanged {panel.Id}, LayoutChildrenChanged {panel.Id}, LayoutSizeChanged {row.Id}, LayoutChanged {added.Id}");
    }

    /// <summary>Checks that children of a parent without a layout keep the positions they were given, and get them back when a layout is removed.</summary>
    [Test]
    public async Task Elements_whose_parent_has_no_layout_keep_the_positions_they_were_given()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var panel = headless.Window.AddBox(new Rect(50f, 60f, 200f, 200f), Color.White);
        var first = panel.AddBox(new Rect(11f, 12f, 20f, 10f), Color.Black);
        var second = panel.AddBox(new Rect(13f, 40f, 30f, 10f), Color.Black);
        headless.RenderFrames();
        var given = Quads(gpu.LastFrame);

        panel.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        headless.RenderFrames();
        var laidOut = Quads(gpu.LastFrame);
        var kept = (first.Bounds, second.Bounds);
        panel.Layout = null;
        headless.RenderFrames();

        await Assert.That(laidOut).IsEqualTo(Format(new Rect(50f, 60f, 200f, 200f), new Rect(50f, 60f, 20f, 10f), new Rect(50f, 70f, 30f, 10f)));
        await Assert.That(kept).IsEqualTo((new Rect(11f, 12f, 20f, 10f), new Rect(13f, 40f, 30f, 10f)));
        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(given);
    }

    /// <summary>Checks that moving a child of a layout changes nothing on screen, and that the position holds once the layout is gone.</summary>
    [Test]
    public async Task A_position_given_under_a_layout_holds_once_the_layout_is_removed()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 200f, 200f), Color.White);
        panel.Layout = new StackLayout();
        var row = panel.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        headless.RenderFrames();

        row.Bounds = new Rect(30f, 40f, 0f, 10f);
        headless.RenderFrames();
        var under = row.LayoutBounds;
        panel.Layout = null;

        await Assert.That(under).IsEqualTo(new Rect(0f, 0f, 200f, 10f));
        await Assert.That(row.LayoutBounds).IsEqualTo(new Rect(30f, 40f, 0f, 10f));
    }

    /// <summary>Checks that adding, reordering and removing children lays them out again.</summary>
    [Test]
    public async Task Adding_moving_and_removing_children_lays_out_again()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        headless.Window.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        var first = headless.Window.AddBox(new Rect(0f, 0f, 1f, 10f), Color.Black);
        var second = headless.Window.AddBox(new Rect(0f, 0f, 2f, 20f), Color.Black);
        headless.RenderFrames();

        var third = headless.Window.AddBox(new Rect(0f, 0f, 3f, 30f), Color.Black);
        headless.RenderFrames();
        var added = Quads(gpu.LastFrame);
        ((Element)third).MoveBefore(first);
        headless.RenderFrames();
        var moved = Quads(gpu.LastFrame);
        first.Remove();
        headless.RenderFrames();

        await Assert.That(added).IsEqualTo(Format(new Rect(0f, 0f, 1f, 10f), new Rect(0f, 10f, 2f, 20f), new Rect(0f, 30f, 3f, 30f)));
        await Assert.That(moved).IsEqualTo(Format(new Rect(0f, 0f, 3f, 30f), new Rect(0f, 30f, 1f, 10f), new Rect(0f, 40f, 2f, 20f)));
        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(new Rect(0f, 0f, 3f, 30f), new Rect(0f, 30f, 2f, 20f)));
        await Assert.That(second.LayoutBounds).IsEqualTo(new Rect(0f, 30f, 2f, 20f));
    }

    /// <summary>Checks that Elements without a size of their own take it from what they hold, up through their ancestors.</summary>
    [Test]
    public async Task A_change_deep_in_a_tree_moves_what_follows_each_ancestor_that_grows()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        var outer = headless.Window.AddGroup();
        outer.Layout = new StackLayout();
        var inner = outer.AddGroup();
        inner.Layout = new StackLayout();
        var leaf = inner.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        var after = headless.Window.AddBox(new Rect(0f, 0f, 5f, 5f), Color.Black);
        headless.RenderFrames();
        var before = (outer.LayoutBounds, after.LayoutBounds);

        leaf.Bounds = new Rect(0f, 0f, 60f, 25f);
        headless.RenderFrames();

        await Assert.That(before).IsEqualTo((new Rect(0f, 0f, 40f, 10f), new Rect(0f, 10f, 5f, 5f)));
        await Assert.That(outer.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 60f, 25f));
        await Assert.That(after.LayoutBounds).IsEqualTo(new Rect(0f, 25f, 5f, 5f));
    }

    /// <summary>Checks that an Element with a layout and no size of its own takes the size of its content where it was put.</summary>
    [Test]
    public async Task A_layout_without_a_size_of_its_own_grows_with_its_content_where_it_was_put()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var card = headless.Window.AddBox(new Rect(10f, 20f, 0f, 0f), Color.White);
        card.Layout = new StackLayout { Gap = 2f };
        card.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);
        headless.RenderFrames();
        var one = card.LayoutBounds;

        card.AddBox(new Rect(0f, 0f, 50f, 10f), Color.Black);
        card.Bounds = new Rect(100f, 200f, 0f, 0f);
        headless.RenderFrames();

        await Assert.That(one).IsEqualTo(new Rect(10f, 20f, 30f, 10f));
        await Assert.That(card.LayoutBounds).IsEqualTo(new Rect(100f, 200f, 50f, 22f));
        await Assert.That(gpu.LastFrame.Quads.Span[0].Bounds).IsEqualTo(new Rect(100f, 200f, 50f, 22f));
    }

    /// <summary>Checks that a Text takes the whole pixels around its shaped line, and that only a change of that size lays out again.</summary>
    [Test]
    public async Task A_text_under_a_layout_takes_the_size_of_its_line()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.Layout = new StackLayout { Axis = LayoutAxis.Horizontal, Alignment = LayoutAlignment.Start };
        var text = headless.Window.AddText(new Point(300f, 300f), "Hello", _font, Color.Black);
        var after = headless.Window.AddBox(new Rect(0f, 0f, 5f, 5f), Color.Black);
        headless.RenderFrames();
        var line = text.Bounds;
        var followed = after.LayoutBounds.X;
        using var log = InvalidationCauseLog.Start(64);

        text.Color = Color.White;
        headless.RenderFrames();
        var recolored = Reasons(log, headless.Window).Count(static reason => reason.StartsWith("Layout", StringComparison.Ordinal));
        text.Content = "Hello, world";
        headless.RenderFrames();

        await Assert.That((line.X, line.Y)).IsEqualTo((0f, 0f));
        await Assert.That(line.Width).IsGreaterThan(0f);
        await Assert.That(followed).IsEqualTo(line.Width);
        await Assert.That(recolored).IsEqualTo(0);
        await Assert.That(after.LayoutBounds.X).IsGreaterThan(followed);
        await Assert.That(text.Origin).IsEqualTo(new Point(300f, 300f));
    }

    /// <summary>Checks that where an Element is can be read at once after a change, before any frame.</summary>
    [Test]
    public async Task Reading_where_an_element_is_lays_out_at_once()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var panel = headless.Window.AddBox(new Rect(10f, 10f, 200f, 200f), Color.White);
        panel.Layout = new StackLayout();
        var first = panel.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        var text = panel.AddText(new Point(0f, 0f), "Hello", _font, Color.Black);

        var added = text.WindowPosition;
        first.Bounds = new Rect(0f, 0f, 0f, 40f);

        await Assert.That(added).IsEqualTo(new Point(10f, 20f));
        await Assert.That(text.Bounds.Y).IsEqualTo(40f);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(0);
    }

    /// <summary>Checks that an Image without a size of its own takes the size of its picture, and a new size with a new picture.</summary>
    [Test]
    public async Task An_image_without_a_size_of_its_own_takes_the_size_of_its_picture()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        var image = headless.Window.AddImage(default, Blank(4, 3));
        headless.RenderFrames();
        var first = image.LayoutBounds;

        image.Picture = Blank(6, 5);
        headless.RenderFrames();

        await Assert.That(first).IsEqualTo(new Rect(0f, 0f, 4f, 3f));
        await Assert.That(image.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 6f, 5f));
        await Assert.That(image.Bounds).IsEqualTo(default(Rect));
    }

    /// <summary>Checks that a Group, which draws nothing itself, presents a frame when a layout makes room for it.</summary>
    [Test]
    public async Task Adding_a_group_to_a_layout_presents_a_frame()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.Layout = new StackLayout { Gap = 8f };
        headless.Window.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        var after = headless.Window.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        headless.RenderFrames();

        headless.Window.AddGroup().MoveBefore(after);
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(after.LayoutBounds.Y).IsEqualTo(26f);
    }

    /// <summary>Checks that mounted Components of a Signal Collection are laid out in the order of their items.</summary>
    [Test]
    public async Task Rows_of_a_signal_collection_are_laid_out_in_the_order_of_their_items()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var items = new SignalCollection<int>([10, 20]);
        var list = headless.Window.MountEach(items, static (setup, item) => setup.AddBox(new Rect(0f, 0f, item, item), Color.Black));
        list.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        headless.RenderFrames();

        items.Insert(0, 5);
        items.Move(2, 1);
        headless.RenderFrames();

        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(new Rect(0f, 0f, 5f, 5f), new Rect(0f, 5f, 20f, 20f), new Rect(0f, 25f, 10f, 10f)));
    }

    /// <summary>Checks that a layout may not change the window while it runs.</summary>
    [Test]
    public async Task A_layout_that_changes_the_window_is_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 10f, 10f), Color.White);

        panel.Layout = new ActingLayout(() => headless.Window.AddBox(default, Color.Black));

        await Assert.That(() => panel.LayoutBounds).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that a layout that throws fails the frame it runs in, and that the window works again once the layout is replaced.</summary>
    [Test]
    public async Task A_window_works_again_after_a_layout_threw()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 200f, 100f), Color.White);
        panel.AddBox(new Rect(5f, 5f, 0f, 10f), Color.Black);
        panel.Layout = new ActingLayout(static () => throw new FormatException("broken layout"));

        await Assert.That(headless.RenderFrames).Throws<FormatException>();
        panel.Layout = new StackLayout();
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Quads.Span[1].Bounds).IsEqualTo(new Rect(0f, 0f, 200f, 10f));
    }

    /// <summary>Checks that a layout that measures an infinite size is named in the failure.</summary>
    [Test]
    public async Task A_layout_that_measures_an_infinite_size_is_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var group = headless.Window.AddGroup();
        group.Layout = new MasonryLayout(2, 0f);
        Element element = group;

        await Assert.That(() => element.LayoutBounds).Throws<InvalidOperationException>().WithMessageContaining(nameof(MasonryLayout));
    }

    /// <summary>Checks that a layout settling on the same places presents no new Damage.</summary>
    [Test]
    public async Task Layout_that_settles_on_the_same_result_presents_no_new_damage()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 200f, 100f), Color.White);
        panel.Layout = new StackLayout();
        var row = panel.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        headless.RenderFrames();

        ((Element)panel).InvalidateLayout();
        row.Bounds = new Rect(7f, 7f, 0f, 10f);
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(gpu.LastFrame.Damage.Length).IsEqualTo(0);
    }

    /// <summary>Checks that on a dense window neither a steady frame nor one that lays rows out again allocates on either thread.</summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task Laying_out_a_dense_window_allocates_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        headless.Window.Layout = new StackLayout { Axis = LayoutAxis.Horizontal, Gap = 4f };
        var rows = new List<Box>();
        for (var i = 0; i < 6; i++)
        {
            var column = headless.Window.AddGroup();
            column.Layout = new StackLayout { Gap = 1f };
            for (var j = 0; j < 50; j++)
            {
                var row = column.AddBox(new Rect(0f, 0f, 126f, 0f), new Color(0.9f, 0.9f, 0.9f));
                row.Layout = new StackLayout { Axis = LayoutAxis.Horizontal, Gap = 2f, Alignment = LayoutAlignment.Center };
                rows.Add(row.AddBox(new Rect(0f, 0f, 6f, 6f), Color.Black));
                row.AddText(default, "Agent run", new Font("Segoe UI", 8f), Color.Black);
            }
        }

        headless.RenderFrames();
        var dot = rows[7];
        for (var i = 1; i <= 30; i++)
        {
            // Every other frame changes a color only, which leaves layout nothing to do.
            if (i % 2 == 0)
                dot.Fill = i % 4 == 0 ? Color.Black : Color.White;
            else
                dot.Bounds = new Rect(0f, 0f, 6f + (i % 4), 6f + (i % 4));

            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.Take(count).Skip(14).ToArray();

        await Assert.That(count).IsEqualTo(31);
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: makes a picture of one color.</summary>
    /// <param name="width">The width, in pixels.</param>
    /// <param name="height">The height, in pixels.</param>
    /// <returns>The picture.</returns>
    private static Picture Blank(int width, int height) => new(new PixelSize(width, height), new Rgba32[width * height]);

    /// <summary>Helper: gets the reason and Element of each cause that concerns one window.</summary>
    /// <param name="log">The log.</param>
    /// <param name="window">The window.</param>
    /// <returns>The causes, oldest first.</returns>
    private static string[] Reasons(InvalidationCauseLog log, Window window) =>
    [
        .. log.ToArray()
            .Where(cause => cause.WindowId == window.Id)
            .Select(static cause => $"{cause.Reason} {(cause.Element == ElementId.Root ? "root" : cause.Element.ToString())}"),
    ];

    /// <summary>Helper: writes the quads of a frame as text, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The rectangles.</returns>
    private static string Quads(FramePacket frame) => Format([.. frame.Quads.ToArray().Select(static quad => quad.Bounds)]);

    /// <summary>Helper: writes rectangles as text, in the order given.</summary>
    /// <param name="rectangles">The rectangles.</param>
    /// <returns>The text.</returns>
    private static string Format(params Rect[] rectangles) => string.Join("; ", rectangles);

    /// <summary>A layout that does something when it arranges.</summary>
    /// <param name="act">What it does.</param>
    private sealed class ActingLayout(Action act) : ILayout
    {
        /// <inheritdoc/>
        public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints) => default;

        /// <inheritdoc/>
        public void Arrange(LayoutChildren children, LayoutSize size) => act();
    }
}
