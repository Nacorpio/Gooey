using Gooey;
using Gooey.Rendering;

/// <summary>Tests that a window presents frames only when something changes, on its render thread.</summary>
public sealed class WindowFrameTests
{
    /// <summary>Checks that a new window presents its first frame.</summary>
    [Test]
    public async Task A_new_window_presents_one_frame()
    {
        var platform = new FakePlatform();
        using var window = OpenWindow(platform, new FakeGpuBackend());

        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that an idle window presents nothing however often the platform runs.</summary>
    [Test]
    public async Task An_idle_window_presents_no_frames()
    {
        var platform = new FakePlatform();
        using var window = OpenFirstFrame(platform, new FakeGpuBackend());

        for (var i = 0; i < 100; i++)
            platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that a new background presents one frame cleared to it.</summary>
    [Test]
    public async Task A_new_background_presents_one_frame_cleared_to_it()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();
        using var window = OpenFirstFrame(platform, gpu);
        var blue = new Color(0.1f, 0.4f, 0.8f);

        window.Background = blue;
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(gpu.Surface!.LastPacket.ClearColor).IsEqualTo(blue);
    }

    /// <summary>Checks that setting the background it already has presents nothing.</summary>
    [Test]
    public async Task Setting_the_same_background_presents_no_frame()
    {
        var platform = new FakePlatform();
        using var window = OpenFirstFrame(platform, new FakeGpuBackend());

        window.Background = window.Background;
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that several changes made before a frame runs present one frame.</summary>
    [Test]
    public async Task Several_changes_before_a_frame_present_one_frame()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();
        using var window = OpenFirstFrame(platform, gpu);

        window.Background = Color.Black;
        window.Invalidate();
        window.Background = new Color(1f, 0f, 0f);
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(gpu.Surface!.LastPacket.ClearColor).IsEqualTo(new Color(1f, 0f, 0f));
    }

    /// <summary>Checks that a resize presents one frame at the new size, and the swap chain resizes once.</summary>
    [Test]
    public async Task A_resize_presents_one_frame_at_the_new_size()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();
        using var window = OpenFirstFrame(platform, gpu);

        window.Resize(new PixelSize(640, 480));
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(gpu.Surface!.Size).IsEqualTo(new PixelSize(640, 480));
        await Assert.That(gpu.Surface.Resizes).IsEqualTo(1);
    }

    /// <summary>Checks that the sizes a drag passes through before a frame runs present one frame, at the last size.</summary>
    [Test]
    public async Task Several_resizes_before_a_frame_present_one_frame_at_the_last_size()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();
        using var window = OpenFirstFrame(platform, gpu);

        window.Resize(new PixelSize(330, 210));
        window.Resize(new PixelSize(340, 220));
        window.Resize(new PixelSize(350, 230));
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(gpu.Surface!.Size).IsEqualTo(new PixelSize(350, 230));
    }

    /// <summary>Checks that a live resize presents exactly one frame for each size the window shows.</summary>
    [Test]
    public async Task A_live_resize_presents_one_frame_per_size_shown()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();
        using var window = OpenFirstFrame(platform, gpu);

        for (var i = 1; i <= 10; i++)
        {
            window.Resize(new PixelSize(320 + i, 200 + i));
            platform.RunPendingFrames();
            window.Flush();
        }

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(11);
        await Assert.That(gpu.Surface!.Resizes).IsEqualTo(10);
    }

    /// <summary>Checks that resizing to the current size presents nothing.</summary>
    [Test]
    public async Task Resizing_to_the_current_size_presents_no_frame()
    {
        var platform = new FakePlatform();
        using var window = OpenFirstFrame(platform, new FakeGpuBackend());

        window.Resize(window.Size);
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that a minimized window, which has no area, presents nothing.</summary>
    [Test]
    public async Task Minimizing_presents_no_frame()
    {
        var platform = new FakePlatform();
        using var window = OpenFirstFrame(platform, new FakeGpuBackend());

        window.Resize(new PixelSize(0, 0));
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(1);
        await Assert.That(window.Size).IsEqualTo(new PixelSize(320, 200));
    }

    /// <summary>Checks that a new window is shown.</summary>
    [Test]
    public async Task A_new_window_is_shown()
    {
        var platform = new FakePlatform();

        using var window = OpenWindow(platform, new FakeGpuBackend());

        await Assert.That(platform.LastWindow.IsVisible).IsTrue();
    }

    /// <summary>Helper: opens a 320 by 200 window.</summary>
    /// <param name="platform">The platform to open it on.</param>
    /// <param name="gpu">The GPU backend to render it with.</param>
    /// <returns>The new window.</returns>
    internal static Window OpenWindow(FakePlatform platform, IGpuBackend gpu) =>
        new(platform, gpu, new WindowOptions("Test", new PixelSize(320, 200)));

    /// <summary>Helper: opens a 320 by 200 window and waits until its first frame is presented.</summary>
    /// <param name="platform">The platform to open it on.</param>
    /// <param name="gpu">The GPU backend to render it with.</param>
    /// <returns>The new window.</returns>
    internal static Window OpenFirstFrame(FakePlatform platform, FakeGpuBackend gpu)
    {
        var window = OpenWindow(platform, gpu);
        platform.RunPendingFrames();
        window.Flush();

        return window;
    }
}
