using System.Runtime.CompilerServices;
using Gooey;

/// <summary>Tests recording Signal writes as Invalidation Causes.</summary>
/// <remarks>A log records only the writes applied on the thread that started it, but another test can run on that thread while this one awaits, so these tests look only at the causes of their own Signals.</remarks>
public sealed class InvalidationCauseLogTests
{
    /// <summary>Checks that a write that changes a Signal is recorded with the Signal and the reason.</summary>
    [Test]
    public async Task A_signal_write_is_recorded_as_an_invalidation_cause()
    {
        var signal = new Signal<int>(0);
        using var log = InvalidationCauseLog.Start(4096);

        signal.Value = 1;

        var causes = CausesOf(log, signal.Id);
        await Assert.That(causes.Length).IsEqualTo(1);
        await Assert.That(causes[0].SignalId).IsEqualTo(signal.Id);
        await Assert.That(causes[0].Reason).IsEqualTo(InvalidationReason.SignalWrite);
    }

    /// <summary>Checks that causes are read back in the order the writes happened.</summary>
    [Test]
    public async Task Causes_are_read_in_the_order_the_writes_happened()
    {
        var first = new Signal<string>("a");
        var second = new Signal<string>("b");
        using var log = InvalidationCauseLog.Start(4096);

        first.Value = "c";
        second.Value = "d";
        first.Value = "e";

        var ids = string.Join(",", CausesOf(log, first.Id, second.Id).Select(static cause => cause.SignalId));
        await Assert.That(ids).IsEqualTo($"{first.Id},{second.Id},{first.Id}");
    }

    /// <summary>Checks that a log does not record a write applied on a thread other than the one that started it.</summary>
    [Test]
    public async Task A_write_applied_on_another_thread_is_not_recorded()
    {
        var signal = new Signal<int>(0);
        using var log = InvalidationCauseLog.Start(16);

        RunOnThread(() =>
        {
            for (var i = 1; i <= 100; i++)
                signal.Value = i;
        });

        await Assert.That(log.TotalRecorded).IsEqualTo(0L);
    }

    /// <summary>Checks that a write queued from another thread is recorded when the UI thread applies it at a drain.</summary>
    [Test]
    public async Task A_write_queued_from_another_thread_is_recorded_when_drained()
    {
        using var frames = new FrameQueue();
        var signal = new Signal<int>(0);
        using var log = InvalidationCauseLog.Start(16);

        RunOnThread(() => signal.Value = 1);
        var beforeDrain = log.TotalRecorded;
        frames.Drain();

        await Assert.That(beforeDrain).IsEqualTo(0L);
        await Assert.That(CausesOf(log, signal.Id).Length).IsEqualTo(1);
    }

    /// <summary>Checks that a write of an equal value records nothing.</summary>
    [Test]
    public async Task A_write_of_an_equal_value_records_no_cause()
    {
        var signal = new Signal<int>(5);
        using var log = InvalidationCauseLog.Start(4096);

        signal.Value = 5;

        await Assert.That(CausesOf(log, signal.Id)).IsEmpty();
    }

    /// <summary>Checks that writes made before the log started, or after it was disposed, are not in it.</summary>
    [Test]
    public async Task A_log_holds_only_writes_made_while_it_was_open()
    {
        var signal = new Signal<int>(0);
        signal.Value = 1;
        var log = InvalidationCauseLog.Start(4096);

        signal.Value = 2;
        log.Dispose();
        signal.Value = 3;

        await Assert.That(CausesOf(log, signal.Id).Length).IsEqualTo(1);
    }

    /// <summary>Checks that a full log drops its oldest causes and keeps the rest in order.</summary>
    [Test]
    public async Task A_full_log_keeps_the_newest_causes_in_order()
    {
        var signal = new Signal<int>(0);
        using var log = InvalidationCauseLog.Start(4);

        for (var i = 1; i <= 10; i++)
            signal.Value = i;

        var causes = log.ToArray();
        await Assert.That(causes.Length).IsEqualTo(4);
        await Assert.That(log.TotalRecorded).IsGreaterThanOrEqualTo(10L);
        for (var i = 1; i < causes.Length; i++)
            await Assert.That(causes[i].Sequence).IsGreaterThan(causes[i - 1].Sequence);
    }

    /// <summary>Checks that a recorded cause cannot hold the written value, or any other object.</summary>
    [Test]
    public async Task A_recorded_cause_holds_no_reference_that_could_carry_the_written_value()
    {
        var holdsReferences = RuntimeHelpers.IsReferenceOrContainsReferences<InvalidationCause>();

        await Assert.That(holdsReferences).IsFalse();
    }

    /// <summary>Checks that writes allocate nothing, whether or not a log is open.</summary>
    [Test]
    public async Task Writes_allocate_nothing_with_or_without_an_open_log()
    {
        var signal = new Signal<int>(0);
        Write(signal, 100);
        var withoutLog = MeasureAllocations(signal, 10_000);
        using var log = InvalidationCauseLog.Start(256);
        Write(signal, 100);

        var withLog = MeasureAllocations(signal, 10_000);

        await Assert.That(withoutLog).IsEqualTo(0L);
        await Assert.That(withLog).IsEqualTo(0L);
        await Assert.That(log.TotalRecorded).IsGreaterThanOrEqualTo(10_100L);
    }

    /// <summary>Reads the causes in a log that came from the given Signals.</summary>
    /// <param name="log">The log to read.</param>
    /// <param name="signalIds">The identifiers of the Signals to keep.</param>
    /// <returns>The causes, oldest first.</returns>
    private static InvalidationCause[] CausesOf(InvalidationCauseLog log, params long[] signalIds) =>
        [.. log.ToArray().Where(cause => signalIds.Contains(cause.SignalId))];

    /// <summary>Runs an action on a new thread and waits for it to finish.</summary>
    /// <param name="action">The action to run.</param>
    private static void RunOnThread(Action action)
    {
        var thread = new Thread(() => action());
        thread.Start();
        thread.Join();
    }

    /// <summary>Measures the bytes allocated on this thread while writing a Signal.</summary>
    /// <param name="signal">The Signal to write.</param>
    /// <param name="count">The number of writes.</param>
    /// <returns>The allocated bytes.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long MeasureAllocations(Signal<int> signal, int count)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        Write(signal, count);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Writes a Signal repeatedly, each write changing the value.</summary>
    /// <param name="signal">The Signal to write.</param>
    /// <param name="count">The number of writes.</param>
    private static void Write(Signal<int> signal, int count)
    {
        for (var i = 0; i < count; i++)
            signal.Value = signal.Value + 1;
    }
}
