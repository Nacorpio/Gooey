using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;
using Gooey.Testing;

/// <summary>Tests that a headless window renders real pixels through Direct3D 12 on the WARP software adapter, as on CI runners without a GPU.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class WarpRenderingTests
{
    /// <summary>
    /// Checks that windows on WARP can render their first frames on several threads at once. WARP crashed the process
    /// when two new surfaces ran their first draw calls at the same time, so this test fails by crashing.
    /// </summary>
    [Test]
    public async Task Windows_on_WARP_render_their_first_frames_on_several_threads_at_once()
    {
        const int WindowsPerThread = 30;
        var presented = 0;
        var threads = new Thread[2];

        for (var t = 0; t < threads.Length; t++)
        {
            threads[t] = new Thread(() =>
            {
                for (var i = 0; i < WindowsPerThread; i++)
                {
                    using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
                    headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), Color.Black, 10f);
                    headless.RenderFrames();
                    Interlocked.Add(ref presented, (int)headless.Timeline.FramesPresented);
                }
            });
            threads[t].Start();
        }

        foreach (var thread in threads)
            thread.Join();

        await Assert.That(presented).IsEqualTo(threads.Length * WindowsPerThread);
    }

    /// <summary>A background whose channels convert to exact 8-bit values: 0.2, 0.4 and 0.8 of 255.</summary>
    private static readonly Color _blue = new(0.2f, 0.4f, 0.8f);

    /// <summary>Checks that the first frame clears every pixel of the window to its background.</summary>
    [Test]
    public async Task The_first_frame_clears_every_pixel_to_the_background()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        headless.Window.Background = _blue;

        headless.RenderFrames();
        var image = headless.Capture();

        await Assert.That(image.Size).IsEqualTo(new PixelSize(64, 48));
        await Assert.That(image.GetPixel(0, 0)).IsEqualTo(new Rgba32(51, 102, 204, 255));
        await Assert.That(image.GetPixel(63, 47)).IsEqualTo(new Rgba32(51, 102, 204, 255));
        await Assert.That(CountPixelsNotEqualTo(image, new Rgba32(51, 102, 204, 255))).IsEqualTo(0);
    }

    /// <summary>Checks that a resize presents a frame of the new size, cleared to the background.</summary>
    [Test]
    public async Task A_resize_renders_a_frame_of_the_new_size()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        headless.RenderFrames();

        headless.Window.Resize(new PixelSize(100, 30));
        headless.RenderFrames();
        var image = headless.Capture();

        await Assert.That(image.Size).IsEqualTo(new PixelSize(100, 30));
        await Assert.That(CountPixelsNotEqualTo(image, new Rgba32(255, 255, 255, 255))).IsEqualTo(0);
    }

    /// <summary>Checks that the idle-window budget holds on WARP: no frames are presented while nothing changes.</summary>
    [Test]
    public async Task An_idle_window_presents_no_frames()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        headless.RenderFrames();

        for (var i = 0; i < 50; i++)
        {
            headless.RenderFrames();
            Thread.Sleep(1);
        }

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that the Frame Timeline records the time and allocations of each frame on both threads.</summary>
    [Test]
    public async Task The_timeline_records_time_and_allocations_per_frame()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        for (var i = 0; i < 10; i++)
        {
            headless.Window.Background = new Color(i / 10f, 0f, 0f);
            headless.RenderFrames();
        }

        var frames = new FrameRecord[16];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(5, count - 5).ToArray();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(10);
        await Assert.That(count).IsEqualTo(10);
        await Assert.That(frames[9].FrameNumber).IsEqualTo(10);
        await Assert.That(steady.All(static frame => frame.RenderTime > TimeSpan.Zero)).IsTrue();
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Checks that the cleared window matches its stored golden image.</summary>
    [Test]
    public void The_cleared_window_matches_its_golden_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        headless.Window.Background = _blue;

        headless.RenderFrames();
        var image = headless.Capture();

        GoldenImage.AssertMatches(image, Path.Combine(AppContext.BaseDirectory, "Golden", "cleared-window.png"));
    }

    /// <summary>Helper: counts the pixels of an image that differ from a color.</summary>
    /// <param name="image">The image.</param>
    /// <param name="color">The color every pixel should have.</param>
    /// <returns>The number of pixels with another color.</returns>
    private static int CountPixelsNotEqualTo(FrameImage image, Rgba32 color)
    {
        var count = 0;
        for (var y = 0; y < image.Size.Height; y++)
        {
            for (var x = 0; x < image.Size.Width; x++)
            {
                if (image.GetPixel(x, y) != color)
                    count++;
            }
        }

        return count;
    }
}
