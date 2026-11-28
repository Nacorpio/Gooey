using Gooey;
using Gooey.Testing;

/// <summary>Tests that the recording backend captures each frame's draw list, so tests assert on it without pixels.</summary>
public sealed class RecordingGpuBackendTests
{
    /// <summary>Checks that a headless window's first frame is recorded with its size and background.</summary>
    [Test]
    public async Task The_first_frame_is_recorded_with_the_window_size_and_background()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(320, 200));

        headless.RenderFrames();

        await Assert.That(gpu.Frames.Count).IsEqualTo(1);
        await Assert.That(gpu.Frames[0].FrameNumber).IsEqualTo(1);
        await Assert.That(gpu.Frames[0].Size).IsEqualTo(new PixelSize(320, 200));
        await Assert.That(gpu.Frames[0].ClearColor).IsEqualTo(Color.White);
    }

    /// <summary>Checks that each presented frame is recorded in order, with what it drew.</summary>
    [Test]
    public async Task Each_presented_frame_is_recorded_in_order()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(320, 200));
        headless.RenderFrames();

        headless.Window.Background = Color.Black;
        headless.RenderFrames();
        headless.Window.Resize(new PixelSize(640, 480));
        headless.RenderFrames();

        await Assert.That(gpu.Frames.Count).IsEqualTo(3);
        await Assert.That(gpu.Frames[1].ClearColor).IsEqualTo(Color.Black);
        await Assert.That(gpu.Frames[2].Size).IsEqualTo(new PixelSize(640, 480));
        await Assert.That(gpu.LastFrame.FrameNumber).IsEqualTo(3);
    }

    /// <summary>Checks that an idle headless window records no frames however often it runs.</summary>
    [Test]
    public async Task An_idle_window_records_no_frames()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(320, 200));
        headless.RenderFrames();

        for (var i = 0; i < 100; i++)
            headless.RenderFrames();

        await Assert.That(gpu.Frames.Count).IsEqualTo(1);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }
}
