using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;
using Gooey.Testing;

/// <summary>Tests that a Box renders real, antialiased pixels through Direct3D 12 on the WARP software adapter, and that its frames allocate nothing.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class BoxRenderingTests
{
    /// <summary>A fill whose channels convert to exact 8-bit values: 0.2, 0.4 and 0.8 of 255.</summary>
    private static readonly Color _blue = new(0.2f, 0.4f, 0.8f);

    /// <summary>The fill as 8-bit pixels.</summary>
    private static readonly Rgba32 _bluePixel = new(51, 102, 204, 255);

    /// <summary>The default background as 8-bit pixels.</summary>
    private static readonly Rgba32 _whitePixel = new(255, 255, 255, 255);

    /// <summary>Checks that a Box fills its inside, leaves its rounded corners and outside clear, and antialiases its curved edge.</summary>
    [Test]
    public async Task A_box_fills_its_inside_and_rounds_its_corners()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);

        headless.RenderFrames();
        var image = headless.Capture();

        await Assert.That(image.GetPixel(32, 24)).IsEqualTo(_bluePixel);
        await Assert.That(image.GetPixel(30, 8)).IsEqualTo(_bluePixel);
        await Assert.That(image.GetPixel(8, 8)).IsEqualTo(_whitePixel);
        await Assert.That(image.GetPixel(4, 24)).IsEqualTo(_whitePixel);
        await Assert.That(CountBlendedPixels(image)).IsGreaterThan(0);
    }

    /// <summary>Checks that the Box matches its stored golden image.</summary>
    [Test]
    public void A_rounded_box_matches_its_golden_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);

        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "rounded-box.png"));
    }

    /// <summary>Checks that a backend prepared before its window opens, and asked again by the window, renders the same Box.</summary>
    [Test]
    public void A_backend_prepared_early_renders_the_same_box()
    {
        var gpu = new Direct3D12Backend { UseWarp = true };
        gpu.Prepare();

        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);
        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "rounded-box.png"));
    }

    /// <summary>Checks that a second window on a backend whose prepared device the first window took renders the same Box.</summary>
    [Test]
    public void A_second_window_on_a_prepared_backend_renders_the_same_box()
    {
        var gpu = new Direct3D12Backend { UseWarp = true };
        using var first = new HeadlessWindow(gpu, new PixelSize(64, 48));
        first.RenderFrames();

        using var second = new HeadlessWindow(gpu, new PixelSize(64, 48));
        second.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);
        second.RenderFrames();

        GoldenImage.AssertMatches(second.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "rounded-box.png"));
    }

    /// <summary>Checks that frames allocate nothing once the Box exists: on the UI thread from the first frame, on the render thread once its GPU objects are warm.</summary>
    [Test]
    public async Task Frames_allocate_nothing_once_the_box_exists()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        var box = headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);

        for (var i = 0; i < 10; i++)
        {
            box.Fill = new Color(i / 10f, 0.4f, 0.8f);
            headless.RenderFrames();
        }

        var frames = new FrameRecord[16];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(5, count - 5).ToArray();

        await Assert.That(count).IsEqualTo(10);
        await Assert.That(frames.AsSpan(0, count).ToArray().Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: counts the pixels that are neither the background nor the fill, which only antialiased edges produce.</summary>
    /// <param name="image">The image.</param>
    /// <returns>The number of blended pixels.</returns>
    private static int CountBlendedPixels(FrameImage image)
    {
        var count = 0;
        for (var y = 0; y < image.Size.Height; y++)
        {
            for (var x = 0; x < image.Size.Width; x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel != _whitePixel && pixel != _bluePixel)
                    count++;
            }
        }

        return count;
    }
}
