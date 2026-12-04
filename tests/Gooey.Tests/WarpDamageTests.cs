using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;
using Gooey.Testing;

/// <summary>Tests that Direct3D 12 on WARP redraws only damaged regions, and that the result is pixel-identical to redrawing everything.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class WarpDamageTests
{
    /// <summary>The size of the windows of the comparison tests.</summary>
    private static readonly PixelSize _size = new(400, 300);

    /// <summary>
    /// Checks that after every step of a series of changes, a window that redraws only damage has the same pixels as a
    /// window with the same Elements that redraws everything, with overlapping, translucent and antialiased edges and
    /// with marks that reach outside their line.
    /// </summary>
    [Test]
    public async Task Frames_with_damage_tracking_are_pixel_identical_to_full_redraws()
    {
        var recorder = new DamageRecorder();
        using var partial = new HeadlessWindow(recorder, _size);
        using var full = HeadlessWindow.OpenOnWarp(_size);
        var partialScene = new Scene(partial.Window);
        var fullScene = new Scene(full.Window);
        partial.RenderFrames();
        full.RenderFrames();

        var differences = new List<string>();
        for (var step = 0; step < Scene.Steps; step++)
        {
            partialScene.Apply(step);
            fullScene.Apply(step);
            full.Window.Invalidate();
            partial.RenderFrames();
            full.RenderFrames();

            var count = CountDifferences(partial.Capture(), full.Capture());
            if (count != 0)
                differences.Add($"step {step}: {count} pixels");
        }

        await Assert.That(differences).IsEmpty();
        await Assert.That(recorder.PartialFrames).IsGreaterThanOrEqualTo(Scene.Steps - 3);
    }

    /// <summary>Checks that a surface draws only inside the damaged regions of a packet, and keeps the rest of earlier frames.</summary>
    [Test]
    public async Task A_surface_keeps_the_pixels_outside_the_damage()
    {
        var gpu = new Direct3D12Backend { UseWarp = true };
        var size = new PixelSize(64, 48);
        using var surface = gpu.CreateSurface(new NativeSurface(NativeSurfaceKind.None, 0), size);
        PixelRect[] everything = [new(0, 0, 64, 48)];
        Quad[] black = [new(new Rect(0f, 0f, 64f, 48f), Color.Black, 0f)];

        // Two frames, so both buffers of the surface hold black: the second draws all of its new buffer.
        surface.Render(new FramePacket(1, size, Color.White, black, Damage: everything));
        surface.Render(new FramePacket(2, size, Color.White, black));
        surface.Render(new FramePacket(3, size, Color.White, default, Damage: new PixelRect[] { new(8, 8, 16, 16) }));
        var image = gpu.CaptureLastFrame();

        await Assert.That(image.GetPixel(8, 8)).IsEqualTo(new Rgba32(255, 255, 255, 255));
        await Assert.That(image.GetPixel(23, 23)).IsEqualTo(new Rgba32(255, 255, 255, 255));
        await Assert.That(image.GetPixel(24, 24)).IsEqualTo(new Rgba32(0, 0, 0, 255));
        await Assert.That(image.GetPixel(7, 8)).IsEqualTo(new Rgba32(0, 0, 0, 255));
    }

    /// <summary>Checks that a surface whose buffers hold nothing, because it is new or was resized, draws everything whatever the damage says.</summary>
    [Test]
    public async Task A_surface_without_earlier_pixels_draws_everything()
    {
        var gpu = new Direct3D12Backend { UseWarp = true };
        using var surface = gpu.CreateSurface(new NativeSurface(NativeSurfaceKind.None, 0), new PixelSize(64, 48));
        var white = new Rgba32(255, 255, 255, 255);
        var images = new List<FrameImage>();

        for (var frame = 1; frame <= 3; frame++)
        {
            surface.Render(new FramePacket(frame, new PixelSize(64, 48), Color.White, default));
            if (frame <= 2)
                images.Add(gpu.CaptureLastFrame());
        }

        for (var frame = 4; frame <= 5; frame++)
        {
            surface.Render(new FramePacket(frame, new PixelSize(80, 40), Color.White, default));
            images.Add(gpu.CaptureLastFrame());
        }

        foreach (var image in images)
            await Assert.That(image.GetPixel(image.Size.Width - 1, image.Size.Height - 1)).IsEqualTo(white);
        await Assert.That(images[^1].Size).IsEqualTo(new PixelSize(80, 40));
    }

    /// <summary>
    /// Checks that no glyph paints outside the pixels its Glyph Run says it may, which are what a change of the Text
    /// damages, across fonts, sizes and positions within a pixel.
    /// </summary>
    /// <param name="family">The font family.</param>
    [Test]
    [Arguments("Segoe UI")]
    [Arguments("Times New Roman")]
    [Arguments("Arial")]
    [Arguments("Consolas")]
    public async Task Glyphs_paint_nothing_outside_the_pixels_of_their_run(string family)
    {
        var recorder = new DamageRecorder();
        using var headless = new HeadlessWindow(recorder, new PixelSize(900, 200));
        var text = headless.Window.AddText(new Point(100f, 40f), "jfy WAgQ|_ÅÉ Ẑ́́g̣̣f", new Font(family, 16f), Color.Black);

        var outside = new List<string>();
        foreach (var size in new[] { 6f, 9.5f, 11f, 13f, 16f, 23.3f, 48f })
        {
            for (var offset = 0f; offset < 1f; offset += 0.3f)
            {
                text.Font = new Font(family, size);
                text.Origin = new Point(100f + offset, 40f + offset);
                headless.RenderFrames();
                var image = headless.Capture();

                var count = 0;
                for (var y = 0; y < image.Size.Height; y++)
                {
                    for (var x = 0; x < image.Size.Width; x++)
                    {
                        if (image.GetPixel(x, y) != new Rgba32(255, 255, 255, 255) && !recorder.LastRun.Contains(new PixelRect(x, y, 1, 1)))
                            count++;
                    }
                }

                if (count != 0)
                    outside.Add($"size {size}, offset {offset}: {count} pixels");
            }
        }

        await Assert.That(outside).IsEmpty();
    }

    /// <summary>Checks that frames that redraw damage allocate nothing on either thread, with changes, reorders, removals and additions.</summary>
    [Test]
    public async Task Frames_with_damage_allocate_nothing_on_both_threads()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var box = headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), Color.Black, 10f);
        var other = headless.Window.AddBox(new Rect(300f, 200f, 48f, 32f), Color.Black, 10f);
        var text = headless.Window.AddText(new Point(100f, 100f), "Damage", new Font("Segoe UI", 16f), Color.Black);
        var passing = headless.Window.AddBox(new Rect(200f, 20f, 8f, 8f), Color.Black);
        headless.RenderFrames();

        for (var i = 0; i < 30; i++)
        {
            box.Fill = new Color(i / 30f, 0.4f, 0.8f);
            text.Origin = new Point(100f + (i % 4), 100f);
            text.Content = i % 2 == 0 ? "Damage" : "Redraw";
            if (i % 2 == 0)
                box.MoveToEnd();
            else
                other.MoveToEnd();
            passing.Remove();
            passing = headless.Window.AddBox(new Rect(200f + (i % 5), 20f, 8f, 8f), Color.Black);
            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(10, count - 10).ToArray();

        await Assert.That(count).IsEqualTo(31);
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: counts the pixels that differ between two images of the same size.</summary>
    /// <param name="first">The first image.</param>
    /// <param name="second">The second image.</param>
    /// <returns>The number of differing pixels.</returns>
    private static int CountDifferences(FrameImage first, FrameImage second)
    {
        var count = 0;
        for (var y = 0; y < first.Size.Height; y++)
        {
            for (var x = 0; x < first.Size.Width; x++)
            {
                if (first.GetPixel(x, y) != second.GetPixel(x, y))
                    count++;
            }
        }

        return count;
    }

    /// <summary>Overlapping Elements and a series of changes to them, built the same way in any window.</summary>
    private sealed class Scene
    {
        /// <summary>The number of steps.</summary>
        public const int Steps = 17;

        /// <summary>The window.</summary>
        private readonly Window _window;

        /// <summary>A translucent rounded Box between pixels.</summary>
        private readonly Box _glass;

        /// <summary>A Box under <see cref="_glass"/>.</summary>
        private readonly Box _under;

        /// <summary>A small Box far from the others.</summary>
        private readonly Box _dot;

        /// <summary>A Text over the Boxes.</summary>
        private readonly Text _label;

        /// <summary>A large Text whose stacked marks and descenders reach outside its line.</summary>
        private readonly Text _tall;

        /// <summary>A Box with a Box and a Text in it that reach outside it, which a step moves.</summary>
        private readonly Box _parent;

        /// <summary>An Element added by a step and removed by a later one.</summary>
        private Element _added;

        /// <summary>Creates the scene in a window.</summary>
        /// <param name="window">The window.</param>
        public Scene(Window window)
        {
            _window = window;
            _under = window.AddBox(new Rect(20.3f, 20.7f, 140f, 90f), new Color(0.9f, 0.5f, 0.1f), 24f);
            _glass = window.AddBox(new Rect(90.5f, 60.25f, 120.4f, 80.6f), new Color(0.1f, 0.3f, 0.9f, 0.4f), 30f);
            _label = window.AddText(new Point(60.3f, 70.4f), "Overlapping jfy", new Font("Segoe UI", 20f), new Color(0f, 0f, 0f, 0.8f));
            _tall = window.AddText(new Point(220.7f, 150.2f), "jẐ́́́g̣̣f", new Font("Segoe UI", 48f), Color.Black);
            _dot = window.AddBox(new Rect(370f, 270f, 9.5f, 9.5f), Color.Black, 4.75f);
            window.AddBox(new Rect(0f, 200f, 400f, 1.5f), new Color(0f, 0f, 0f, 0.5f));
            _parent = window.AddBox(new Rect(240.25f, 20.5f, 90f, 50f), new Color(0.2f, 0.6f, 0.6f, 0.5f), 10f);
            _parent.AddBox(new Rect(60.4f, 30.2f, 60f, 40f), new Color(0.8f, 0.8f, 0.1f, 0.5f), 8f);
            _parent.AddText(new Point(-20.3f, -6.4f), "Nested jfy", new Font("Segoe UI", 18f), Color.Black);
        }

        /// <summary>Applies one step of changes.</summary>
        /// <param name="step">The step, from <c>0</c> to one less than <see cref="Steps"/>.</param>
        public void Apply(int step)
        {
            switch (step)
            {
                case 0:
                    _glass.Fill = new Color(0.1f, 0.8f, 0.3f, 0.4f);
                    break;
                case 1:
                    _glass.Bounds = new Rect(101.75f, 66.1f, 120.4f, 80.6f);
                    break;
                case 2:
                    _label.Color = new Color(0.7f, 0f, 0.2f, 0.9f);
                    break;
                case 3:
                    _label.Origin = new Point(61.55f, 72.9f);
                    break;
                case 4:
                    _dot.Fill = new Color(1f, 0f, 0f, 0.6f);
                    break;
                case 5:
                    _label.Content = "Short";
                    break;
                case 6:
                    _tall.Origin = new Point(222.2f, 130.8f);
                    break;
                case 7:
                    _under.MoveToEnd();
                    break;
                case 8:
                    _added = _window.AddBox(new Rect(40.5f, 40.5f, 60f, 60f), new Color(0.5f, 0f, 0.5f, 0.5f), 12f);
                    break;
                case 9:
                    _glass.CornerRadius = 2f;
                    break;
                case 10:
                    _added.Remove();
                    break;
                case 11:
                    _tall.Remove();
                    break;
                case 12:
                    _label.Font = new Font("Segoe UI", 34f);
                    _dot.Bounds = new Rect(4.4f, 270.4f, 9.5f, 9.5f);
                    break;
                case 13:
                    _label.MoveToEnd();
                    break;
                case 14:
                    _window.AddText(new Point(-6.5f, 280.5f), "Clipped at the edge", new Font("Segoe UI", 18f), Color.Black);
                    break;
                case 15:
                    _under.Bounds = new Rect(320.5f, -20.5f, 140f, 90f);
                    break;
                default:
                    _parent.Bounds = new Rect(130.6f, 215.1f, 90f, 50f);
                    break;
            }
        }
    }

    /// <summary>Direct3D 12 on WARP that also counts the frames that redrew less than everything, and keeps what text may paint.</summary>
    private sealed class DamageRecorder : IGpuBackend, IFrameCapture
    {
        /// <summary>The backend that renders.</summary>
        private readonly Direct3D12Backend _inner = new() { UseWarp = true };

        /// <summary>Gets the number of frames whose damage was not the whole window.</summary>
        public int PartialFrames { get; private set; }

        /// <summary>Gets the pixels the first Glyph Run of the last frame may paint.</summary>
        public PixelRect LastRun { get; private set; }

        /// <inheritdoc/>
        public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size) => new Surface(this, _inner.CreateSurface(surface, size));

        /// <inheritdoc/>
        public FrameImage CaptureLastFrame() => _inner.CaptureLastFrame();

        /// <summary>A surface that counts partial frames on their way to another surface.</summary>
        /// <param name="owner">The recorder.</param>
        /// <param name="inner">The surface that renders.</param>
        private sealed class Surface(DamageRecorder owner, IGpuSurface inner) : IGpuSurface
        {
            /// <inheritdoc/>
            public void WaitUntilReady() => inner.WaitUntilReady();

            /// <inheritdoc/>
            public void Render(in FramePacket packet)
            {
                if (packet.Damage.Length != 1 || packet.Damage.Span[0] != new PixelRect(0, 0, packet.Size.Width, packet.Size.Height))
                    owner.PartialFrames++;

                if (!packet.GlyphRuns.IsEmpty)
                    owner.LastRun = packet.GlyphRuns.Span[0].Bounds;

                inner.Render(packet);
            }

            /// <inheritdoc/>
            public void Dispose() => inner.Dispose();
        }
    }
}
