using Gooey;

/// <summary>Tests that a window drains its UI thread's Frame Queue once per frame boundary.</summary>
public sealed class WindowFrameQueueTests
{
    /// <summary>Checks that a Signal written on another thread keeps its value until the window's next frame.</summary>
    [Test]
    public async Task A_signal_written_on_another_thread_changes_at_the_next_frame()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        var signal = new Signal<int>(0);

        var writer = new Thread(() => signal.Value = 5);
        writer.Start();
        writer.Join();
        var beforeFrame = signal.Value;
        window.Invalidate();
        platform.RunPendingFrames();

        await Assert.That(beforeFrame).IsEqualTo(0);
        await Assert.That(signal.Value).IsEqualTo(5);
    }

    /// <summary>Checks that a window opened on a thread that has a Frame Queue drains that queue.</summary>
    [Test]
    public async Task A_window_uses_the_frame_queue_its_thread_already_has()
    {
        using var queue = new FrameQueue();
        var platform = new FakePlatform();

        using var window = WindowFrameTests.OpenWindow(platform, new FakeGpuBackend());

        await Assert.That(window.FrameQueue).IsSameReferenceAs(queue);
    }

    /// <summary>Checks that a window that created the Frame Queue of its thread removes it when disposed.</summary>
    [Test]
    public async Task Disposing_a_window_removes_the_frame_queue_it_created()
    {
        var platform = new FakePlatform();
        var window = WindowFrameTests.OpenWindow(platform, new FakeGpuBackend());
        var created = FrameQueue.Current;

        window.Dispose();

        await Assert.That(created).IsSameReferenceAs(window.FrameQueue);
        await Assert.That(FrameQueue.Current).IsNull();
    }
}
