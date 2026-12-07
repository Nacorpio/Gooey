using Gooey;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests virtualized lists: only the items in view exist, and what a list does stays right as items, sizes and the view change.</summary>
public sealed class VirtualizationTests
{
    /// <summary>The height of the rows of items that know no other, which is also the estimate of the layout.</summary>
    private const float Estimate = 20f;

    /// <summary>Checks that a list of 100,000 items builds only the items in view and a margin around them.</summary>
    [Test]
    public async Task A_list_of_100000_items_builds_only_the_items_in_view()
    {
        using var scene = new Scene();
        var (scroller, list) = scene.List(Items(100_000));

        scene.RenderFrames();

        // The scroller is one quad, and the rows of 20 to 40 pixels fill the view of 400 pixels with 64 pixels of margin below.
        await Assert.That(scene.Frame.Quads.Length).IsBetween(10, 30);
        await Assert.That(scroller.ScrollContentSize.Height).IsBetween((100_000 * Estimate) - 1000f, (100_000 * Estimate) + 1000f);
        await Assert.That(list.IsRemoved).IsFalse();
    }

    /// <summary>Checks that children are reused: scrolling through the whole list builds no more of them than the view needs.</summary>
    [Test]
    public async Task Scrolling_reuses_the_children_it_built()
    {
        using var scene = new Scene();
        var (scroller, _) = scene.List(Items(100_000));
        scene.RenderFrames();
        var built = scene.Built;

        for (var i = 1; i <= 200; i++)
        {
            scroller.ScrollOffset = new Point(0f, i * 10_000f);
            scene.RenderFrames();
        }

        await Assert.That(scene.Built).IsBetween(built, 30);
        await Assert.That(scene.Frame.Quads.Length).IsBetween(10, 30);
    }

    /// <summary>Checks that scrolling to an item puts it at the top of the view.</summary>
    [Test]
    public async Task Scrolling_to_an_item_puts_it_at_the_top_of_the_view()
    {
        using var scene = new Scene();
        var (scroller, list) = scene.List(Items(100_000));
        scene.RenderFrames();

        scene.Layout.ScrollToItem(list, 5000);
        scene.RenderFrames();

        // The items in the margin above it were measured, so the view follows them to keep item 5000 at the top.
        await Assert.That(scroller.ScrollOffset.Y).IsGreaterThanOrEqualTo(5000 * Estimate);
        await Assert.That(scene.Frame.Quads.Span.ToArray().Any(static quad => quad.Bounds.Y == 0f && quad.Bounds.Height == HeightOf(5000))).IsTrue();
    }

    /// <summary>Checks that the item at the top of the view stays at the same pixel when items above it turn out to differ from the estimate.</summary>
    [Test]
    public async Task The_item_at_the_top_of_the_view_stays_at_the_same_pixel()
    {
        using var scene = new Scene();
        var (scroller, _) = scene.List(Items(100_000));
        scene.RenderFrames();
        scroller.ScrollOffset = new Point(0f, 1000f);
        scene.RenderFrames();
        var (height, top) = scene.RowAtTop();

        // Items above the view that were never built are larger than the estimate, and are measured now.
        scroller.ScrollOffset = new Point(0f, scroller.ScrollOffset.Y - 15f);
        scene.RenderFrames();

        await Assert.That(scene.YOfRow(height)).IsEqualTo(top + 15f);
    }

    /// <summary>Checks that the list reacts to an insert, a removal and a move on its own.</summary>
    [Test]
    public async Task The_list_reacts_to_inserts_removals_and_moves()
    {
        using var scene = new Scene();
        var items = new SignalCollection<Row>(Items(1000));
        var (scroller, _) = scene.List(items);
        scene.RenderFrames();

        items.Insert(0, new Row(90f));
        scene.RenderFrames();
        var inserted = scene.Heights();

        items.RemoveAt(0);
        scene.RenderFrames();
        var removed = scene.Heights();

        items.Move(0, 2);
        scene.RenderFrames();
        var moved = scene.Heights();

        await Assert.That(inserted[0]).IsEqualTo(90f);
        await Assert.That(removed[0]).IsEqualTo(HeightOf(0));
        await Assert.That(string.Join(',', moved.Take(3))).IsEqualTo(string.Join(',', HeightOf(1), HeightOf(2), HeightOf(0)));
        await Assert.That(scroller.ScrollContentSize.Height).IsGreaterThan(0f);
    }

    /// <summary>Checks that children kept for later are not drawn when another Element has a z-index, which draws by stacking contexts.</summary>
    [Test]
    public async Task Hidden_children_are_not_drawn_when_an_element_has_a_z_index()
    {
        var plain = QuadsAfterScrolling(withBadge: false);

        var stacked = QuadsAfterScrolling(withBadge: true);

        // The badge is one quad more; a child kept for later would be another.
        await Assert.That(stacked).IsEqualTo(plain + 1);
    }

    /// <summary>Checks that edits made before the list is first laid out are followed.</summary>
    [Test]
    public async Task Edits_before_the_first_layout_are_followed()
    {
        using var scene = new Scene();
        var items = new SignalCollection<Row>(Items(10));
        var (scroller, _) = scene.List(items);

        items.Insert(5, new Row(100f));
        items.RemoveAt(0);
        items.Move(2, 8);
        scene.RenderFrames();

        await Assert.That(scroller.ScrollContentSize.Height).IsGreaterThan(0f);
        await Assert.That(scene.Heights().Count).IsEqualTo(10);
    }

    /// <summary>Checks that the layout of the window still places its children, which an Element at index zero must not stop.</summary>
    [Test]
    public async Task The_layout_of_the_window_places_its_children()
    {
        using var scene = new Scene();
        scene.Window.Layout = new StackLayout();
        var box = scene.Window.AddBox(new Rect(0f, 0f, 0f, 30f), Color.Black);

        scene.RenderFrames();

        await Assert.That(box.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 400f, 30f));
    }

    /// <summary>Checks that scrolling frames of a list of different heights allocate nothing once warm.</summary>
    [Test]
    public async Task Scrolled_frames_allocate_nothing_once_warm()
    {
        using var scene = new Scene();
        var (scroller, _) = scene.List(Items(100_000));

        // Going over the range once builds the most children it ever needs in view, and measures the items in it.
        for (var i = 0; i < 60; i++)
        {
            scroller.ScrollOffset = new Point(0f, 5000f + (i * 37f));
            scene.RenderFrames();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 60; i++)
        {
            scroller.ScrollOffset = new Point(0f, 5000f + ((59 - i) * 37f));
            scene.RenderFrames();
        }

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsEqualTo(0L);
    }

    /// <summary>Scrolls a list through many views and counts the quads of the last frame.</summary>
    /// <param name="withBadge">Whether an Element with a z-index is in the window, which makes the window draw by stacking contexts.</param>
    /// <returns>The number of quads.</returns>
    private static int QuadsAfterScrolling(bool withBadge)
    {
        using var scene = new Scene();
        var (scroller, _) = scene.List(Items(100_000));
        if (withBadge)
            scene.Window.AddBox(new Rect(300f, 0f, 20f, 20f), Color.Black).ZIndex = 1;

        scene.RenderFrames();
        for (var i = 1; i <= 20; i++)
        {
            scroller.ScrollOffset = new Point(0f, i * 10_000f);
            scene.RenderFrames();
        }

        return scene.Frame.Quads.Length;
    }

    /// <summary>Gets the height of the row of an item: it varies, so that sizes differ from the estimate.</summary>
    /// <param name="index">The index of the item.</param>
    /// <returns>The height, in physical pixels.</returns>
    private static float HeightOf(int index) => 20f + (index % 50);

    /// <summary>Gets items whose heights vary with their index.</summary>
    /// <param name="count">The number of items.</param>
    /// <returns>The items.</returns>
    private static IEnumerable<Row> Items(int count) => Enumerable.Range(0, count).Select(static index => new Row(HeightOf(index)));

    /// <summary>The value of an item: the height of its row.</summary>
    /// <param name="Height">The height, in physical pixels.</param>
    private sealed record Row(float Height);

    /// <summary>A decoder for platforms without one, which these tests do not need.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("These tests decode no pictures.");
    }

    /// <summary>A window over a recording backend with a virtualized list in it.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The platform of the window.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>The number of times the Component of a row ran.</summary>
        private int _built;

        /// <summary>Opens a window of 400 by 400 pixels.</summary>
        public Scene()
        {
            _platform = new HeadlessPlatform { Fonts = new FakeFontSystem(), PictureDecoder = new NoPictures() };
            Window = new Window(_platform, Gpu, new WindowOptions("Virtualization", new PixelSize(400, 400)));
        }

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Gets the layout of the list.</summary>
        public VirtualListLayout Layout { get; } = new() { EstimatedItemHeight = Estimate };

        /// <summary>Gets the packet of the last frame.</summary>
        public FramePacket Frame => Gpu.LastFrame;

        /// <summary>Gets the number of rows that were built.</summary>
        public int Built => _built;

        /// <summary>Adds a scrolling Box of 400 by 400 pixels with a virtualized list inside.</summary>
        /// <param name="items">The items.</param>
        /// <returns>The scrolling Box and the list.</returns>
        public (Box Scroller, Element List) List(IEnumerable<Row> items) => List(items as SignalCollection<Row> ?? new SignalCollection<Row>(items));

        /// <summary>Adds a scrolling Box of 400 by 400 pixels with a virtualized list inside.</summary>
        /// <param name="items">The items.</param>
        /// <returns>The scrolling Box and the list.</returns>
        public (Box Scroller, Element List) List(SignalCollection<Row> items)
        {
            var scroller = Window.AddBox(new Rect(0f, 0f, 400f, 400f), Color.White);
            scroller.Overflow = Overflow.Scroll;
            var list = scroller.MountVirtual(items, RowOf, Layout);

            return (scroller, list);
        }

        /// <summary>Gets the heights of the rows drawn, from the top of the view down, leaving out the scroller itself.</summary>
        /// <returns>The heights.</returns>
        public float[] Heights() => Frame.Quads.Span.ToArray().Skip(1).OrderBy(static quad => quad.Bounds.Y).Select(static quad => quad.Bounds.Height).ToArray();

        /// <summary>Gets the row that covers the top of the view.</summary>
        /// <returns>Its height, and how far its top is from the top of the view.</returns>
        public (float Height, float Top) RowAtTop()
        {
            var row = Frame.Quads.Span.ToArray().Skip(1).Where(static quad => quad.Bounds.Y <= 0f).MaxBy(static quad => quad.Bounds.Y);

            return (row.Bounds.Height, row.Bounds.Y);
        }

        /// <summary>Gets where the row of a height is, which no other row in view has.</summary>
        /// <param name="height">The height of the row.</param>
        /// <returns>The distance of its top from the top of the view.</returns>
        public float YOfRow(float height) => Frame.Quads.Span.ToArray().Skip(1).Single(quad => quad.Bounds.Height == height).Bounds.Y;

        /// <summary>Runs the requested frame and waits until it is presented.</summary>
        public void RenderFrames()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();

        /// <summary>The Component of a row: a Box as high as its item says.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="item">The item.</param>
        /// <returns>The row.</returns>
        private Element RowOf(ComponentSetup setup, VirtualItem<Row> item)
        {
            _built++;
            var box = setup.AddBox(new Rect(0f, 0f, 0f, item.Item.Value.Height), Color.Black);
            ((Element)box).Bind(item.Item, box, static (box, row) => box.Bounds = new Rect(0f, 0f, 0f, row.Height));

            return box;
        }
    }
}
