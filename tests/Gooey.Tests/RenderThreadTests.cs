using Gooey;
using Gooey.Platform;
using Gooey.Rendering;

/// <summary>Tests that GPU work happens only on a window's render thread.</summary>
public sealed class RenderThreadTests
{
    /// <summary>Checks that the surface is created and rendered on one thread that is not the UI thread.</summary>
    [Test]
    public async Task The_gpu_surface_is_created_and_rendered_on_the_render_thread()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();

        using var window = WindowFrameTests.OpenFirstFrame(platform, gpu);

        var uiThread = Environment.CurrentManagedThreadId;
        await Assert.That(gpu.Surface!.CreatingThreadId).IsNotEqualTo(uiThread);
        await Assert.That(gpu.Surface.RenderingThreadId).IsEqualTo(gpu.Surface.CreatingThreadId);
    }

    /// <summary>Checks that the render thread waits until the surface is ready before each frame it presents.</summary>
    [Test]
    public async Task The_render_thread_waits_for_the_surface_before_each_frame()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();
        using var window = WindowFrameTests.OpenFirstFrame(platform, gpu);

        window.Background = Color.Black;
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(gpu.Surface!.Waits).IsEqualTo(2);
    }

    /// <summary>Checks that closing the window disposes the surface on the render thread before the close returns.</summary>
    [Test]
    public async Task Closing_the_window_disposes_the_surface_on_the_render_thread()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();
        var window = WindowFrameTests.OpenFirstFrame(platform, gpu);

        window.Close();

        await Assert.That(window.IsClosed).IsTrue();
        await Assert.That(gpu.Surface!.DisposingThreadId).IsEqualTo(gpu.Surface.CreatingThreadId);
        await Assert.That(platform.DispatchPending()).IsFalse();
    }

    /// <summary>Checks that a new window asks its GPU backend, on the UI thread, to prepare before the surface is created.</summary>
    [Test]
    public async Task A_new_window_asks_its_GPU_backend_to_prepare_before_creating_its_surface()
    {
        var platform = new FakePlatform();
        var gpu = new FakeGpuBackend();

        using var window = WindowFrameTests.OpenFirstFrame(platform, gpu);

        await Assert.That(gpu.Prepares).IsEqualTo(1);
        await Assert.That(gpu.PreparingThreadId).IsEqualTo(Environment.CurrentManagedThreadId);
        await Assert.That(gpu.PreparedBeforeSurface).IsTrue();
    }

    /// <summary>Checks that a closed window ignores changes and presents nothing more.</summary>
    [Test]
    public async Task A_closed_window_presents_no_frames()
    {
        var platform = new FakePlatform();
        var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        window.Close();

        window.Background = Color.Black;
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that the window may only be changed on the thread that created it.</summary>
    [Test]
    public async Task Changing_the_window_from_another_thread_throws()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());

        Exception? thrown = null;
        var other = new Thread(() =>
        {
            try
            {
                window.Background = Color.Black;
            }
            catch (Exception exception)
            {
                thrown = exception;
            }
        });
        other.Start();
        other.Join();

        await Assert.That(thrown).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Checks that a failure on the render thread reaches the UI thread when it waits for frames.</summary>
    [Test]
    public async Task A_render_thread_failure_is_rethrown_by_flush()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenWindow(platform, new FailingGpuBackend());
        platform.RunPendingFrames();

        await Assert.That(window.Flush).Throws<NotSupportedException>();
    }

    /// <summary>A GPU backend that cannot create a surface.</summary>
    private sealed class FailingGpuBackend : IGpuBackend
    {
        /// <inheritdoc/>
        public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size) => throw new NotSupportedException("No GPU.");
    }
}
