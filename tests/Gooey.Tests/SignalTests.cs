using System.Runtime.CompilerServices;
using Gooey;

/// <summary>Tests reading, writing and subscribing to a Signal.</summary>
public sealed class SignalTests
{
    /// <summary>Checks that a new Signal holds its initial value.</summary>
    [Test]
    public async Task A_new_signal_holds_its_initial_value()
    {
        var signal = new Signal<int>(42);

        var value = signal.Value;

        await Assert.That(value).IsEqualTo(42);
    }

    /// <summary>Checks that a written value is read back.</summary>
    [Test]
    public async Task A_written_value_is_read_back()
    {
        var signal = new Signal<string>("draft");

        signal.Value = "sent";

        await Assert.That(signal.Value).IsEqualTo("sent");
    }

    /// <summary>Checks that a subscriber receives the new value when a write changes it.</summary>
    [Test]
    public async Task A_write_that_changes_the_value_notifies_the_subscriber()
    {
        var signal = new Signal<int>(1);
        var log = new List<int>();
        using var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));

        signal.Value = 2;
        signal.Value = 3;

        await Assert.That(string.Join(",", log)).IsEqualTo("2,3");
    }

    /// <summary>Checks that writing an equal value does not notify.</summary>
    [Test]
    public async Task A_write_of_an_equal_value_does_not_notify()
    {
        var signal = new Signal<string>("draft");
        var log = new List<string>();
        using var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));

        signal.Value = new string("draft".AsSpan());

        await Assert.That(log).IsEmpty();
    }

    /// <summary>Checks that every subscriber is notified.</summary>
    [Test]
    public async Task Every_subscriber_is_notified()
    {
        var signal = new Signal<int>(0);
        var first = new List<int>();
        var second = new List<int>();
        using var firstSubscription = signal.Subscribe(first, static (log, value) => log.Add(value));
        using var secondSubscription = signal.Subscribe(second, static (log, value) => log.Add(value));

        signal.Value = 7;

        await Assert.That(string.Join(",", first)).IsEqualTo("7");
        await Assert.That(string.Join(",", second)).IsEqualTo("7");
    }

    /// <summary>Checks that disposing a subscription stops its notifications.</summary>
    [Test]
    public async Task Disposing_the_subscription_stops_notifications()
    {
        var signal = new Signal<int>(0);
        var log = new List<int>();
        var subscription = signal.Subscribe(log, static (log, value) => log.Add(value));
        signal.Value = 1;

        subscription.Dispose();
        signal.Value = 2;

        await Assert.That(string.Join(",", log)).IsEqualTo("1");
    }

    /// <summary>Checks that a subscriber can unsubscribe while it is being notified.</summary>
    [Test]
    public async Task A_subscriber_can_unsubscribe_while_being_notified()
    {
        var signal = new Signal<int>(0);
        var later = new List<int>();
        var holder = new SubscriptionHolder();
        holder.Subscription = signal.Subscribe(holder, static (holder, _) => holder.Subscription!.Dispose());
        using var laterSubscription = signal.Subscribe(later, static (log, value) => log.Add(value));

        signal.Value = 1;
        signal.Value = 2;

        await Assert.That(string.Join(",", later)).IsEqualTo("1,2");
    }

    /// <summary>Checks that a Signal does not keep a subscribed target alive.</summary>
    [Test]
    public async Task A_dropped_subscriber_is_not_kept_alive_by_the_signal()
    {
        var signal = new Signal<int>(0);
        var target = SubscribeTargetAndDropIt(signal);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        signal.Value = 1;

        await Assert.That(target.TryGetTarget(out _)).IsFalse();
    }

    /// <summary>Checks that reading and writing a subscribed Signal allocate nothing once warmed up.</summary>
    [Test]
    public async Task Steady_state_reads_and_writes_allocate_nothing()
    {
        var signal = new Signal<int>(0);
        var counter = new Counter();
        using var subscription = signal.Subscribe(counter, static (counter, value) => counter.Total += value);
        ReadAndWrite(signal, 100);

        // The minimum of several rounds ignores the one-off allocations of the runtime on a busy machine.
        var allocated = long.MaxValue;
        for (var round = 0; round < 5; round++)
            allocated = Math.Min(allocated, MeasureAllocations(signal, 10_000));

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(counter.Total).IsGreaterThan(0L);
    }

    /// <summary>Measures the bytes allocated on this thread while reading and writing a Signal.</summary>
    /// <param name="signal">The Signal to read and write.</param>
    /// <param name="count">The number of writes.</param>
    /// <returns>The allocated bytes.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long MeasureAllocations(Signal<int> signal, int count)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        ReadAndWrite(signal, count);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Writes a Signal repeatedly, each write reading the previous value.</summary>
    /// <param name="signal">The Signal to read and write.</param>
    /// <param name="count">The number of writes.</param>
    private static void ReadAndWrite(Signal<int> signal, int count)
    {
        for (var i = 0; i < count; i++)
            signal.Value = signal.Value + 1;
    }

    /// <summary>Subscribes a new target to a Signal and keeps no strong reference to it.</summary>
    /// <param name="signal">The Signal to subscribe to.</param>
    /// <returns>A weak reference to the target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<List<int>> SubscribeTargetAndDropIt(Signal<int> signal)
    {
        var target = new List<int>();
        signal.Subscribe(target, static (log, value) => log.Add(value));
        return new(target);
    }

    /// <summary>Adds up the values it receives.</summary>
    private sealed class Counter
    {
        /// <summary>Gets or sets the sum of the received values. The default is 0.</summary>
        public long Total { get; set; }
    }

    /// <summary>Holds a subscription so its own callback can dispose it.</summary>
    private sealed class SubscriptionHolder
    {
        /// <summary>Gets or sets the subscription. The default is <see langword="null"/>.</summary>
        public IDisposable? Subscription { get; set; }
    }
}
