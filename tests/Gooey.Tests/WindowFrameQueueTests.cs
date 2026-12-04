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

    /// <summary>Checks that a changed window still presents when a queued write throws, and the caller still gets the exception.</summary>
    [Test]
    public async Task A_changed_window_presents_the_frame_when_a_queued_write_throws()
    {
        var blue = new Color(0.1f, 0.4f, 0.8f);

        var (message, framesPresented, clearColor) = RunOnNewThread(() =>
        {
            var platform = new FakePlatform();
            var gpu = new FakeGpuBackend();
            using var window = WindowFrameTests.OpenFirstFrame(platform, gpu);
            WriteFromAnotherThreadToAThrowingSubscriber();
            window.Background = blue;

            var thrown = Catch(platform.RunPendingFrames);
            platform.RunPendingFrames();
            window.Flush();

            return (thrown?.Message, window.Timeline.FramesPresented, gpu.Surface!.LastPacket.ClearColor);
        });

        await Assert.That(message).IsEqualTo("Subscriber failed.");
        await Assert.That(framesPresented).IsEqualTo(2);
        await Assert.That(clearColor).IsEqualTo(blue);
    }

    /// <summary>Checks that a window keeps presenting later changes after a queued write threw during a frame.</summary>
    [Test]
    public async Task A_window_presents_later_changes_after_a_queued_write_throws()
    {
        var blue = new Color(0.1f, 0.4f, 0.8f);

        var clearColor = RunOnNewThread(() =>
        {
            var platform = new FakePlatform();
            var gpu = new FakeGpuBackend();
            using var window = WindowFrameTests.OpenFirstFrame(platform, gpu);
            WriteFromAnotherThreadToAThrowingSubscriber();
            window.Invalidate();
            Catch(platform.RunPendingFrames);

            window.Background = blue;
            platform.RunPendingFrames();
            window.Flush();

            return gpu.Surface!.LastPacket.ClearColor;
        });

        await Assert.That(clearColor).IsEqualTo(blue);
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

    /// <summary>Helper: runs code and returns what it threw.</summary>
    /// <param name="body">The code to run.</param>
    /// <returns>The exception, or <see langword="null"/> if <paramref name="body"/> returned.</returns>
    private static Exception? Catch(Action body)
    {
        try
        {
            body();
        }
        catch (Exception exception)
        {
            return exception;
        }

        return null;
    }

    /// <summary>Helper: queues a write, from another thread, to a new Signal whose subscriber throws.</summary>
    private static void WriteFromAnotherThreadToAThrowingSubscriber()
    {
        var signal = new Signal<int>(0);
        signal.Subscribe(signal, static (_, _) => throw new NotSupportedException("Subscriber failed."));

        var writer = new Thread(() => signal.Value = 5);
        writer.Start();
        writer.Join();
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
