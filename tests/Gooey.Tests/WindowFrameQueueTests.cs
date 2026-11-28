using System.Runtime.ExceptionServices;
using Gooey;

/// <summary>Tests that a window drains its UI thread's Frame Queue once per frame boundary.</summary>
/// <remarks>
/// <para>
/// Each test runs its window on a dedicated thread, because a Frame Queue is current per thread and test threads are
/// shared with other tests.
/// </para>
/// </remarks>
public sealed class WindowFrameQueueTests
{
    /// <summary>Checks that a Signal written on another thread keeps its value until the window's next frame.</summary>
    [Test]
    public async Task A_signal_written_on_another_thread_changes_at_the_next_frame()
    {
        var (beforeFrame, afterFrame) = RunOnNewThread(static () =>
        {
            var platform = new FakePlatform();
            using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
            var signal = new Signal<int>(0);

            var writer = new Thread(() => signal.Value = 5);
            writer.Start();
            writer.Join();
            var before = signal.Value;
            window.Invalidate();
            platform.RunPendingFrames();

            return (before, signal.Value);
        });

        await Assert.That(beforeFrame).IsEqualTo(0);
        await Assert.That(afterFrame).IsEqualTo(5);
    }

    /// <summary>Checks that a window opened on a thread that has a Frame Queue drains that queue.</summary>
    [Test]
    public async Task A_window_uses_the_frame_queue_its_thread_already_has()
    {
        var usesIt = RunOnNewThread(static () =>
        {
            using var queue = new FrameQueue();
            using var window = WindowFrameTests.OpenWindow(new FakePlatform(), new FakeGpuBackend());

            return ReferenceEquals(window.FrameQueue, queue);
        });

        await Assert.That(usesIt).IsTrue();
    }

    /// <summary>Checks that a window that created the Frame Queue of its thread removes it when disposed.</summary>
    [Test]
    public async Task Disposing_a_window_removes_the_frame_queue_it_created()
    {
        var (createdByWindow, currentAfterDispose) = RunOnNewThread(static () =>
        {
            var window = WindowFrameTests.OpenWindow(new FakePlatform(), new FakeGpuBackend());
            var created = ReferenceEquals(FrameQueue.Current, window.FrameQueue);

            window.Dispose();

            return (created, FrameQueue.Current);
        });

        await Assert.That(createdByWindow).IsTrue();
        await Assert.That(currentAfterDispose).IsNull();
    }

    /// <summary>Helper: runs code on a new thread and returns its result.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="body">The code to run.</param>
    /// <returns>What <paramref name="body"/> returned.</returns>
    private static T RunOnNewThread<T>(Func<T> body)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = body();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.Start();
        thread.Join();

        failure?.Throw();

        return result;
    }
}
