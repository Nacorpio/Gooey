using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests, through the recording backend, which regions of a window each frame packet says must be redrawn.</summary>
public sealed class DamageTrackingTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(320, 200);

    /// <summary>The whole of a window of <see cref="_size"/>.</summary>
    private static readonly PixelRect _everything = new(0, 0, 320, 200);

    /// <summary>Checks that a window's first frame redraws everything.</summary>
    [Test]
    public async Task The_first_frame_damages_everything()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);

        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(_everything));
    }

    /// <summary>Checks that a change of a Box damages its rectangle and the pixel around it that its antialiased edge may reach.</summary>
    [Test]
    public async Task Changing_a_box_damages_the_pixels_it_covers()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var box = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        box.Fill = Color.White;
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 22, 22)));
    }

    /// <summary>Checks that a Box at fractional coordinates damages every pixel its edges touch.</summary>
    [Test]
    public async Task A_box_between_pixels_damages_every_pixel_its_edges_touch()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.AddBox(new Rect(10.5f, 10.25f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 23, 23)));
    }

    /// <summary>Checks that adding a Box damages where it is.</summary>
    [Test]
    public async Task Adding_a_box_damages_where_it_is()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.AddBox(new Rect(100f, 50f, 10f, 10f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(99, 49, 12, 12)));
    }

    /// <summary>Checks that moving a Box far away damages where it was and where it is, as two regions.</summary>
    [Test]
    public async Task Moving_a_box_damages_where_it_was_and_where_it_is()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var box = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        box.Bounds = new Rect(250f, 150f, 20f, 20f);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 22, 22), new PixelRect(249, 149, 22, 22)));
    }

    /// <summary>Checks that a Box moved twice between frames damages only where it was last drawn and where it is.</summary>
    [Test]
    public async Task A_box_moved_twice_before_a_frame_does_not_damage_the_place_it_was_never_drawn()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var box = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        box.Bounds = new Rect(250f, 10f, 20f, 20f);
        box.Bounds = new Rect(250f, 150f, 20f, 20f);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 22, 22), new PixelRect(249, 149, 22, 22)));
    }

    /// <summary>Checks that removing an Element damages where it and every Element below it were drawn.</summary>
    [Test]
    public async Task Removing_an_element_damages_where_it_and_its_children_were()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var parent = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        parent.AddBox(new Rect(250f, 150f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        parent.Remove();
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 22, 22), new PixelRect(249, 149, 22, 22)));
    }

    /// <summary>Checks that an Element removed before it was ever drawn damages nothing.</summary>
    [Test]
    public async Task An_element_added_and_removed_between_frames_damages_nothing()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black).Remove();
        headless.RenderFrames();

        await Assert.That(gpu.Frames.Count).IsEqualTo(2);
        await Assert.That(Damage(gpu)).IsEqualTo(Format());
    }

    /// <summary>Checks that moving an Element to the front redraws it and its children where they are, and draws them last.</summary>
    [Test]
    public async Task Reordering_an_element_damages_it_and_its_children()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var first = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        first.AddBox(new Rect(250f, 150f, 20f, 20f), Color.Black);
        headless.Window.AddBox(new Rect(150f, 80f, 20f, 20f), Color.White);
        headless.RenderFrames();

        first.MoveToFront();
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 22, 22), new PixelRect(249, 149, 22, 22)));
        await Assert.That(gpu.LastFrame.Quads.Span[0].Bounds).IsEqualTo(new Rect(150f, 80f, 20f, 20f));
        await Assert.That(gpu.LastFrame.Quads.Span[1].Bounds).IsEqualTo(new Rect(10f, 10f, 20f, 20f));
    }

    /// <summary>Checks that moving the front Element to the front changes nothing, so it presents nothing.</summary>
    [Test]
    public async Task Moving_the_front_element_to_the_front_presents_no_frame()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var box = headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        headless.RenderFrames();
        var frames = gpu.Frames.Count;

        box.MoveToFront();
        headless.RenderFrames();

        await Assert.That(gpu.Frames.Count).IsEqualTo(frames);
    }

    /// <summary>Checks that changes whose regions overlap or lie close are merged into one region.</summary>
    [Test]
    public async Task Nearby_changes_are_merged_into_one_region()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        headless.Window.AddBox(new Rect(25f, 10f, 20f, 20f), Color.Black);
        headless.Window.AddBox(new Rect(48f, 10f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(9, 9, 60, 22)));
    }

    /// <summary>Checks that many scattered changes are merged into a few regions that do not overlap and cover every change.</summary>
    [Test]
    public async Task Many_scattered_changes_are_merged_into_a_few_regions_that_cover_them()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(2000, 2000));
        var boxes = new List<Box>();
        for (var i = 0; i < 40; i++)
            boxes.Add(headless.Window.AddBox(new Rect(i % 8 * 250f + 10f, i / 8 * 400f + 10f, 4f, 4f), Color.Black));
        headless.RenderFrames();

        foreach (var box in boxes)
            box.Fill = Color.White;
        headless.RenderFrames();
        var regions = gpu.LastFrame.Damage.ToArray();

        await Assert.That(regions.Length).IsLessThanOrEqualTo(MergingDamageStrategy.Default.MaxRegions);
        await Assert.That(boxes.All(box => regions.Any(region => region.Contains(PixelRect.Covering(box.Bounds, 1))))).IsTrue();
        await Assert.That(regions.SelectMany((region, i) => regions.Skip(i + 1).Where(region.Intersects))).IsEmpty();
    }

    /// <summary>Checks that changes that add up to most of the window redraw everything.</summary>
    [Test]
    public async Task Changes_over_most_of_the_window_damage_everything()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.AddBox(new Rect(0f, 0f, 320f, 60f), Color.Black);
        headless.Window.AddBox(new Rect(0f, 130f, 320f, 60f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(_everything));
    }

    /// <summary>Checks that an app can replace how damage is merged, for example to redraw everything on every change.</summary>
    [Test]
    public async Task An_app_can_replace_the_damage_strategy()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        headless.Window.DamageStrategy = new MergingDamageStrategy { FullRedrawFraction = 0d };
        headless.RenderFrames();

        headless.Window.AddBox(new Rect(10f, 10f, 2f, 2f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(_everything));
    }

    /// <summary>Checks that a resize redraws everything at the new size.</summary>
    [Test]
    public async Task A_resize_damages_everything()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.Resize(new PixelSize(400, 300));
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(new PixelRect(0, 0, 400, 300)));
    }

    /// <summary>Checks that a resize back to the old size before a frame still redraws everything.</summary>
    [Test]
    public async Task A_resize_and_back_before_a_frame_damages_everything()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.Resize(new PixelSize(400, 300));
        headless.Window.Resize(_size);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(_everything));
    }

    /// <summary>Checks that a new background redraws everything.</summary>
    [Test]
    public async Task A_new_background_damages_everything()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.Background = Color.Black;
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(_everything));
    }

    /// <summary>Checks that an app that invalidates the window redraws everything, since the window cannot know what changed.</summary>
    [Test]
    public async Task Invalidating_the_window_damages_everything()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.Invalidate();
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(_everything));
    }

    /// <summary>Checks that a change outside the client area presents a frame with no damage.</summary>
    [Test]
    public async Task A_change_outside_the_window_damages_nothing()
    {
        var (gpu, headless) = Open();
        using var window = headless;

        headless.Window.AddBox(new Rect(500f, 500f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format());
    }

    /// <summary>Checks that a change of a Text damages the line it drew before and the line it draws after.</summary>
    [Test]
    public async Task Changing_a_text_damages_the_old_line_and_the_new_one()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var text = headless.Window.AddText(new Point(10f, 10f), "mmmmmmmm", new Font("Segoe UI", 16f), Color.Black);
        headless.RenderFrames();
        var before = gpu.LastFrame.GlyphRuns.Span[0].Bounds;

        text.Origin = new Point(150f, 150f);
        headless.RenderFrames();
        var after = gpu.LastFrame.GlyphRuns.Span[0].Bounds;

        await Assert.That(Damage(gpu)).IsEqualTo(Format(before, after));
        await Assert.That(after).IsEqualTo(before with { X = before.X + 140, Y = before.Y + 140 });
        await Assert.That(before.X).IsBetween(5, 12);
        await Assert.That(before.Width).IsBetween((int)text.Bounds.Width, (int)text.Bounds.Width + 12);
        await Assert.That(before.Height).IsBetween(8, (int)text.Bounds.Height + 6);
    }

    /// <summary>Checks that a shorter text damages the whole of the longer line it replaces.</summary>
    [Test]
    public async Task A_shorter_text_damages_the_whole_of_the_longer_line()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var text = headless.Window.AddText(new Point(10f, 10f), "mmmmmmmm", new Font("Segoe UI", 16f), Color.Black);
        headless.RenderFrames();
        var before = gpu.LastFrame.GlyphRuns.Span[0].Bounds;

        text.Content = "m";
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo(Format(before));
    }

    /// <summary>Checks that a frame the render thread never drew passes its damage on to the frame that replaces it.</summary>
    [Test]
    public async Task A_replaced_frame_passes_its_damage_to_the_frame_that_replaces_it()
    {
        var gpu = new GatedGpuBackend();
        var platform = new FakePlatform();
        using var window = new Window(platform, gpu, new WindowOptions("Gated", _size));
        var first = window.AddBox(new Rect(10f, 10f, 20f, 20f), Color.Black);
        var second = window.AddBox(new Rect(250f, 150f, 20f, 20f), Color.Black);
        gpu.Open.Set();
        platform.RunPendingFrames();
        window.Flush();
        gpu.Open.Reset();
        gpu.Waiting.Reset();

        // The render thread takes this frame and stops at the gate, so the next two wait, and the newer replaces the older.
        window.AddBox(new Rect(100f, 100f, 2f, 2f), Color.Black);
        platform.RunPendingFrames();
        gpu.Waiting.Wait();
        first.Fill = Color.White;
        platform.RunPendingFrames();
        second.Fill = Color.White;
        platform.RunPendingFrames();
        gpu.Open.Set();
        window.Flush();

        await Assert.That(gpu.Damage.Count).IsEqualTo(3);
        await Assert.That(gpu.Damage[2]).IsEqualTo(Format(new PixelRect(9, 9, 22, 22), new PixelRect(249, 149, 22, 22)));
    }

    /// <summary>Helper: opens a recorded headless window and presents its first frame.</summary>
    /// <returns>The backend and the window.</returns>
    private static (RecordingGpuBackend Gpu, HeadlessWindow Window) Open()
    {
        var gpu = new RecordingGpuBackend();
        var headless = new HeadlessWindow(gpu, _size);
        headless.RenderFrames();

        return (gpu, headless);
    }

    /// <summary>Helper: gets the damage of the last recorded frame as text.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>The regions, in a stable order.</returns>
    private static string Damage(RecordingGpuBackend gpu) => Format(gpu.LastFrame.Damage.ToArray());

    /// <summary>Helper: writes regions as text, in a stable order, so two sets compare exactly.</summary>
    /// <param name="regions">The regions.</param>
    /// <returns>The text.</returns>
    private static string Format(params PixelRect[] regions) =>
        string.Join("; ", regions.OrderBy(static region => region.Y).ThenBy(static region => region.X));

    /// <summary>A GPU backend whose render thread waits at a gate before each frame.</summary>
    private sealed class GatedGpuBackend : IGpuBackend, IGpuSurface
    {
        /// <summary>Gets the gate frames wait at.</summary>
        public ManualResetEventSlim Open { get; } = new();

        /// <summary>Gets the event set when the render thread reaches the gate.</summary>
        public ManualResetEventSlim Waiting { get; } = new();

        /// <summary>Gets the damage of each rendered frame, as text.</summary>
        public List<string> Damage { get; } = [];

        /// <inheritdoc/>
        public IGpuSurface CreateSurface(Gooey.Platform.NativeSurface surface, PixelSize size) => this;

        /// <inheritdoc/>
        public void WaitUntilReady()
        {
            Waiting.Set();
            Open.Wait();
        }

        /// <inheritdoc/>
        public void Render(in FramePacket packet) => Damage.Add(Format(packet.Damage.ToArray()));

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }
}
