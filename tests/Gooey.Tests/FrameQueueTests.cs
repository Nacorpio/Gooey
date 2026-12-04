using System.Runtime.CompilerServices;
using Gooey;

/// <summary>Tests writing Signals from other threads, which takes effect when the Frame Queue is drained.</summary>
public sealed class FrameQueueTests
{
    /// <summary>Checks that a write from another thread is not applied before the queue is drained.</summary>
    [Test]
    public async Task A_write_from_another_thread_waits_for_the_frame_boundary()
    {
        using var frames = new FrameQueue();
        var signal = new Signal<int>(0);
        var log = new List<int>();
        using var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));

        RunOnThread(() => signal.Value = 5);

        await Assert.That(signal.Value).IsEqualTo(0);
        await Assert.That(log).IsEmpty();
    }

    /// <summary>Checks that draining the queue applies a write made on another thread.</summary>
    [Test]
    public async Task Draining_applies_a_write_from_another_thread()
    {
        using var frames = new FrameQueue();
        var signal = new Signal<int>(0);
        var log = new List<int>();
        using var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));
        RunOnThread(() => signal.Value = 5);

        frames.Drain();

        await Assert.That(signal.Value).IsEqualTo(5);
        await Assert.That(string.Join(",", log)).IsEqualTo("5");
    }

    /// <summary>Checks that several writes to one Signal before a drain notify once, with the last value.</summary>
    [Test]
    public async Task Several_writes_before_a_drain_notify_once_with_the_last_value()
    {
        using var frames = new FrameQueue();
        var signal = new Signal<int>(0);
        var log = new List<int>();
        using var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));
        RunOnThread(() =>
        {
            signal.Value = 1;
            signal.Value = 2;
            signal.Value = 3;
        });

        frames.Drain();

        await Assert.That(string.Join(",", log)).IsEqualTo("3");
    }

    /// <summary>Checks that queued writes are applied in the order the Signals were first written.</summary>
    [Test]
    public async Task Queued_writes_are_applied_in_order()
    {
        using var frames = new FrameQueue();
        var first = new Signal<int>(0);
        var second = new Signal<int>(0);
        var log = new List<string>();
        using var firstSubscription = first.Subscribe(log, static (log, value) => log.Add($"first={value}"));
        using var secondSubscription = second.Subscribe(log, static (log, value) => log.Add($"second={value}"));
        RunOnThread(() =>
        {
            second.Value = 1;
            first.Value = 1;
            second.Value = 2;
        });

        frames.Drain();

        await Assert.That(string.Join(",", log)).IsEqualTo("second=2,first=1");
    }

    /// <summary>Checks that a write on the UI thread is applied at once while a Frame Queue exists.</summary>
    [Test]
    public async Task A_write_on_the_ui_thread_is_applied_at_once()
    {
        using var frames = new FrameQueue();
        var signal = new Signal<int>(0);

        signal.Value = 4;

        await Assert.That(signal.Value).IsEqualTo(4);
    }

    /// <summary>Checks that a drain with no new writes notifies no one.</summary>
    [Test]
    public async Task A_second_drain_without_new_writes_notifies_no_one()
    {
        using var frames = new FrameQueue();
        var signal = new Signal<int>(0);
        var log = new List<int>();
        using var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));
        RunOnThread(() => signal.Value = 5);
        frames.Drain();

        frames.Drain();

        await Assert.That(string.Join(",", log)).IsEqualTo("5");
    }

    /// <summary>Checks that writes from several threads at once each end with that thread's last write, notified once.</summary>
    [Test]
    public async Task Writes_from_several_threads_at_once_keep_the_order_of_each_signal()
    {
        const int ThreadCount = 8;
        const int WritesPerThread = 2_000;
        using var frames = new FrameQueue();
        var signals = new Signal<int>[ThreadCount];
        var logs = new List<int>[ThreadCount];
        var subscriptions = new IDisposable[ThreadCount];
        for (var i = 0; i < ThreadCount; i++)
        {
            signals[i] = new(0);
            logs[i] = [];
            subscriptions[i] = signals[i].Subscribe(logs[i], static (log, value) => log.Add(value));
        }

        RunOnThreadsAtOnce(ThreadCount, index =>
        {
            for (var value = 1; value <= WritesPerThread; value++)
                signals[index].Value = value;
        });
        frames.Drain();

        foreach (var subscription in subscriptions)
            subscription.Dispose();

        foreach (var log in logs)
            await Assert.That(string.Join(",", log)).IsEqualTo("2000");
    }

    /// <summary>Checks that writes from several threads to one Signal notify once, with the last write of one of the threads.</summary>
    [Test]
    public async Task Writes_from_several_threads_to_one_signal_notify_once_with_a_last_write()
    {
        const int ThreadCount = 8;
        const int WritesPerThread = 2_000;
        using var frames = new FrameQueue();
        var signal = new Signal<int>(0);
        var log = new List<int>();
        using var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));

        RunOnThreadsAtOnce(ThreadCount, index =>
        {
            for (var value = 1; value <= WritesPerThread; value++)
                signal.Value = index * 1_000_000 + value;
        });
        frames.Drain();

        await Assert.That(log.Count).IsEqualTo(1);
        await Assert.That(log[0] % 1_000_000).IsEqualTo(WritesPerThread);
    }

    /// <summary>Checks that draining on a thread other than the UI thread throws.</summary>
    [Test]
    public async Task Draining_on_another_thread_throws()
    {
        using var frames = new FrameQueue();
        Exception? thrown = null;

        RunOnThread(() =>
        {
            try
            {
                frames.Drain();
            }
            catch (InvalidOperationException exception)
            {
                thrown = exception;
            }
        });

        await Assert.That(thrown).IsNotNull();
    }

    /// <summary>Checks that the writes queued after one that throws are applied in the same drain.</summary>
    [Test]
    public async Task A_write_that_throws_does_not_stop_the_writes_after_it()
    {
        using var frames = new FrameQueue();
        var failing = new Signal<int>(0);
        var second = new Signal<int>(0);
        var items = new SignalCollection<int>();
        var failure = new FormatException("first");
        using var subscription = failing.Subscribe(failure, static (failure, _) => throw failure);
        RunOnThread(() =>
        {
            failing.Value = 1;
            second.Value = 1;
            items.Add(1);
        });

        var thrown = CatchFrom(frames.Drain);

        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(second.Value).IsEqualTo(1);
        await Assert.That(items.Count).IsEqualTo(1);
    }

    /// <summary>Checks that a drain in which several writes throw throws all of their exceptions together, in order.</summary>
    [Test]
    public async Task Several_writes_that_throw_are_reported_together()
    {
        using var frames = new FrameQueue();
        var first = new Signal<int>(0);
        var second = new Signal<int>(0);
        var firstFailure = new FormatException("first");
        var secondFailure = new FormatException("second");
        using var firstSubscription = first.Subscribe(firstFailure, static (failure, _) => throw failure);
        using var secondSubscription = second.Subscribe(secondFailure, static (failure, _) => throw failure);
        RunOnThread(() =>
        {
            first.Value = 1;
            second.Value = 1;
        });

        var thrown = CatchFrom(frames.Drain);

        var inner = (thrown as AggregateException)?.InnerExceptions;
        await Assert.That(inner?.Count).IsEqualTo(2);
        await Assert.That(inner![0]).IsSameReferenceAs(firstFailure);
        await Assert.That(inner[1]).IsSameReferenceAs(secondFailure);
    }

    /// <summary>Checks that Signals and Signal Collections written after a drain that threw are queued again.</summary>
    [Test]
    public async Task Writes_made_after_a_drain_that_threw_are_applied_by_the_next_drain()
    {
        using var frames = new FrameQueue();
        var failing = new Signal<int>(0);
        var second = new Signal<int>(0);
        var items = new SignalCollection<int>();
        var failure = new FormatException("first");
        var subscription = failing.Subscribe(failure, static (failure, _) => throw failure);
        RunOnThread(() =>
        {
            failing.Value = 1;
            second.Value = 1;
            items.Add(1);
        });
        CatchFrom(frames.Drain);
        subscription.Dispose();
        RunOnThread(() =>
        {
            failing.Value = 2;
            second.Value = 2;
            items.Add(2);
        });

        frames.Drain();

        await Assert.That(failing.Value).IsEqualTo(2);
        await Assert.That(second.Value).IsEqualTo(2);
        await Assert.That(string.Join(",", items)).IsEqualTo("1,2");
    }

    /// <summary>Checks that queueing writes on another thread and draining them allocate nothing once warmed up.</summary>
    [Test]
    public async Task Steady_state_queueing_and_draining_allocate_nothing()
    {
        using var frames = new FrameQueue();
        var signals = new Signal<int>[64];
        var counter = new Counter();
        var subscriptions = new IDisposable[signals.Length];
        for (var i = 0; i < signals.Length; i++)
        {
            signals[i] = new(0);
            subscriptions[i] = signals[i].Subscribe(counter, static (counter, value) => counter.Total += value);
        }

        using var writer = new Writer(signals);
        writer.Write(1);
        frames.Drain();
        writer.Write(2);
        frames.Drain();

        var queued = writer.Write(100);
        var drained = MeasureDrain(frames);

        foreach (var subscription in subscriptions)
            subscription.Dispose();

        await Assert.That(queued).IsEqualTo(0L);
        await Assert.That(drained).IsEqualTo(0L);
        await Assert.That(counter.Total).IsGreaterThan(0L);
    }

    /// <summary>Measures the bytes allocated on this thread while draining a Frame Queue.</summary>
    /// <param name="frames">The Frame Queue to drain.</param>
    /// <returns>The allocated bytes.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long MeasureDrain(FrameQueue frames)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        frames.Drain();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Runs an action on this thread and catches what it throws.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The exception, or <see langword="null"/> if the action threw none.</returns>
    private static Exception? CatchFrom(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs an action on a new thread and waits for it to finish.</summary>
    /// <param name="action">The action to run.</param>
    private static void RunOnThread(Action action)
    {
        var thread = new Thread(() => action());
        thread.Start();
        thread.Join();
    }

    /// <summary>Runs an action on several new threads that start together, and waits for all of them to finish.</summary>
    /// <param name="count">The number of threads.</param>
    /// <param name="action">The action to run, called with the index of its thread.</param>
    private static void RunOnThreadsAtOnce(int count, Action<int> action)
    {
        using var start = new Barrier(count);
        var threads = new Thread[count];
        for (var i = 0; i < count; i++)
        {
            var index = i;
            threads[i] = new(() =>
            {
                start.SignalAndWait();
                action(index);
            });
            threads[i].Start();
        }

        foreach (var thread in threads)
            thread.Join();
    }

    /// <summary>Adds up the values it receives.</summary>
    private sealed class Counter
    {
        /// <summary>Gets or sets the sum of the received values. The default is 0.</summary>
        public long Total { get; set; }
    }

    /// <summary>Writes a set of Signals from one long-lived thread and measures what the writes allocate there.</summary>
    private sealed class Writer : IDisposable
    {
        /// <summary>The Signals to write.</summary>
        private readonly Signal<int>[] _signals;

        /// <summary>The thread that writes the Signals.</summary>
        private readonly Thread _thread;

        /// <summary>Released to start a run on the writing thread.</summary>
        private readonly SemaphoreSlim _start = new(0);

        /// <summary>Released by the writing thread when a run ends.</summary>
        private readonly SemaphoreSlim _finished = new(0);

        /// <summary>The bytes the last run allocated on the writing thread.</summary>
        private long _allocated;

        /// <summary>The number of times each Signal is written in the next run, or 0 to stop the thread.</summary>
        private int _rounds;

        /// <summary>Creates a Writer whose thread waits for the first run.</summary>
        /// <param name="signals">The Signals to write.</param>
        public Writer(Signal<int>[] signals)
        {
            _signals = signals;
            _thread = new(Loop);
            _thread.Start();
        }

        /// <summary>Writes each Signal several times on the writing thread and waits for it to finish.</summary>
        /// <param name="rounds">The number of times each Signal is written.</param>
        /// <returns>The bytes the writes allocated on the writing thread.</returns>
        public long Write(int rounds)
        {
            _rounds = rounds;
            _start.Release();
            _finished.Wait();
            return _allocated;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _rounds = 0;
            _start.Release();
            _thread.Join();
            _start.Dispose();
            _finished.Dispose();
        }

        /// <summary>Runs on the writing thread, one run per release of the start semaphore.</summary>
        private void Loop()
        {
            while (true)
            {
                _start.Wait();
                if (_rounds == 0)
                    return;

                _allocated = Run(_signals, _rounds);
                _finished.Release();
            }
        }

        /// <summary>Writes the Signals and measures the bytes allocated on this thread.</summary>
        /// <param name="signals">The Signals to write.</param>
        /// <param name="rounds">The number of times each Signal is written.</param>
        /// <returns>The allocated bytes.</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long Run(Signal<int>[] signals, int rounds)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var round = 1; round <= rounds; round++)
            {
                foreach (var signal in signals)
                    signal.Value = round;
            }

            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }
}
