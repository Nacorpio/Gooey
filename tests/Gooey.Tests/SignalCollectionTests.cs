using System.Runtime.CompilerServices;
using Gooey;

/// <summary>Tests the changes a Signal Collection reports to its subscribers.</summary>
public sealed class SignalCollectionTests
{
    /// <summary>Checks that inserting an item reports one Insert change at its index.</summary>
    [Test]
    public async Task Inserting_an_item_reports_one_insert_at_its_index()
    {
        var messages = new SignalCollection<string>(["a", "c"]);
        var log = Subscribe(messages);

        messages.Insert(1, "b");

        await Assert.That(string.Join(",", messages)).IsEqualTo("a,b,c");
        await Assert.That(log.ToString()).IsEqualTo("Insert 1 b");
    }

    /// <summary>Checks that adding an item reports one Insert change at the end.</summary>
    [Test]
    public async Task Adding_an_item_reports_one_insert_at_the_end()
    {
        var messages = new SignalCollection<string>(["a"]);
        var log = Subscribe(messages);

        messages.Add("b");

        await Assert.That(string.Join(",", messages)).IsEqualTo("a,b");
        await Assert.That(log.ToString()).IsEqualTo("Insert 1 b");
    }

    /// <summary>Checks that removing an item reports one Remove change at its former index.</summary>
    [Test]
    public async Task Removing_an_item_reports_one_remove_at_its_index()
    {
        var messages = new SignalCollection<string>(["a", "b", "c"]);
        var log = Subscribe(messages);

        messages.RemoveAt(1);

        await Assert.That(string.Join(",", messages)).IsEqualTo("a,c");
        await Assert.That(log.ToString()).IsEqualTo("Remove 1 b");
    }

    /// <summary>Checks that moving an item reports one Move change with both indices.</summary>
    [Test]
    public async Task Moving_an_item_reports_one_move_with_both_indices()
    {
        var messages = new SignalCollection<string>(["a", "b", "c", "d"]);
        var log = Subscribe(messages);

        messages.Move(0, 2);

        await Assert.That(string.Join(",", messages)).IsEqualTo("b,c,a,d");
        await Assert.That(log.ToString()).IsEqualTo("Move 0->2 a");
    }

    /// <summary>Checks that replacing an item reports one Replace change with the old and new items.</summary>
    [Test]
    public async Task Replacing_an_item_reports_one_replace_at_its_index()
    {
        var messages = new SignalCollection<string>(["a", "b"]);
        var log = Subscribe(messages);

        messages[1] = "B";

        await Assert.That(string.Join(",", messages)).IsEqualTo("a,B");
        await Assert.That(log.ToString()).IsEqualTo("Replace 1 b->B");
    }

    /// <summary>Checks that replacing an item with an equal one, or moving an item to its own index, reports nothing.</summary>
    [Test]
    public async Task An_edit_that_changes_nothing_reports_nothing()
    {
        var messages = new SignalCollection<string>(["a", "b"]);
        var log = Subscribe(messages);

        messages[0] = new string("a".AsSpan());
        messages.Move(1, 1);

        await Assert.That(log.ToString()).IsEqualTo("");
    }

    /// <summary>Checks that an edit outside the collection throws and reports nothing.</summary>
    [Test]
    public async Task An_edit_outside_the_collection_throws_and_reports_nothing()
    {
        var messages = new SignalCollection<string>(["a"]);
        var log = Subscribe(messages);

        await Assert.That(() => messages.Move(0, 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => messages.RemoveAt(1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(log.ToString()).IsEqualTo("");
    }

    /// <summary>Checks that a batch that mixes every kind of edit reports its changes in order when it ends.</summary>
    [Test]
    public async Task A_batch_reports_its_changes_in_order_when_it_ends()
    {
        var messages = new SignalCollection<string>(["a", "b", "c"]);
        var log = Subscribe(messages);
        string duringBatch;

        using (messages.BeginBatch())
        {
            messages.Add("d");
            messages.RemoveAt(0);
            messages.Move(2, 0);
            messages[1] = "B";
            messages.Insert(1, "x");
            duringBatch = log.ToString();
        }

        await Assert.That(duringBatch).IsEqualTo("");
        await Assert.That(string.Join(",", messages)).IsEqualTo("d,x,B,c");
        await Assert.That(log.ToString()).IsEqualTo("Insert 3 d | Remove 0 a | Move 2->0 d | Replace 1 b->B | Insert 1 x");
    }

    /// <summary>Checks that a batch inside another batch reports nothing until the outer batch ends.</summary>
    [Test]
    public async Task A_nested_batch_reports_when_the_outer_batch_ends()
    {
        var messages = new SignalCollection<string>();
        var log = Subscribe(messages);
        string afterInnerBatch;

        using (messages.BeginBatch())
        {
            messages.Add("a");
            using (messages.BeginBatch())
                messages.Add("b");

            afterInnerBatch = log.ToString();
            messages.Add("c");
        }

        await Assert.That(afterInnerBatch).IsEqualTo("");
        await Assert.That(log.ToString()).IsEqualTo("Insert 0 a | Insert 1 b | Insert 2 c");
    }

    /// <summary>Checks that an edit a subscriber makes while a batch is being reported is reported after the rest of the batch.</summary>
    [Test]
    public async Task An_edit_made_while_a_batch_is_reported_is_reported_after_it()
    {
        var messages = new SignalCollection<string>();
        var log = Subscribe(messages);
        using var echo = messages.Subscribe(messages, static (messages, change) =>
        {
            if (change.Item == "a")
                messages.Add("echo");
        });

        using (messages.BeginBatch())
        {
            messages.Add("a");
            messages.Add("b");
        }

        await Assert.That(string.Join(",", messages)).IsEqualTo("a,b,echo");
        await Assert.That(log.ToString()).IsEqualTo("Insert 0 a | Insert 1 b | Insert 2 echo");
    }

    /// <summary>Checks that clearing reports the removal of each item, last first, together.</summary>
    [Test]
    public async Task Clearing_reports_one_remove_for_each_item()
    {
        var messages = new SignalCollection<string>(["a", "b"]);
        var log = Subscribe(messages);

        messages.Clear();
        messages.Clear();

        await Assert.That(messages.Count).IsEqualTo(0);
        await Assert.That(log.ToString()).IsEqualTo("Remove 1 b | Remove 0 a");
    }

    /// <summary>Checks that clearing from another thread removes the items the collection holds when the Frame Queue is drained.</summary>
    [Test]
    public async Task Clearing_from_another_thread_removes_the_items_held_at_the_drain()
    {
        using var frames = new FrameQueue();
        var messages = new SignalCollection<string>(["a"]);
        var log = Subscribe(messages);
        var writer = new Thread(() =>
        {
            messages.Add("b");
            messages.Clear();
            messages.Add("c");
        });
        writer.Start();
        writer.Join();

        frames.Drain();

        await Assert.That(string.Join(",", messages)).IsEqualTo("c");
        await Assert.That(log.ToString()).IsEqualTo("Insert 1 b | Remove 1 b | Remove 0 a | Insert 0 c");
    }

    /// <summary>Checks that a subscriber that subscribes during a batch is told only about the edits made after it subscribed.</summary>
    [Test]
    public async Task A_subscription_made_during_a_batch_reports_only_later_edits()
    {
        var messages = new SignalCollection<string>();
        ChangeLog log;

        using (messages.BeginBatch())
        {
            messages.Add("a");
            log = Subscribe(messages);
            messages.Add("b");
        }

        await Assert.That(log.ToString()).IsEqualTo("Insert 1 b");
    }

    /// <summary>Checks that a subscriber that throws keeps neither other subscribers nor later changes from being reported.</summary>
    [Test]
    public async Task A_subscriber_that_throws_does_not_stop_the_reports()
    {
        var messages = new SignalCollection<string>();
        using var broken = messages.Subscribe(messages, static (_, change) =>
        {
            if (change.Item == "a")
                throw new NotSupportedException("broken subscriber");
        });
        var log = Subscribe(messages);

        await Assert
            .That(() =>
            {
                using (messages.BeginBatch())
                {
                    messages.Add("a");
                    messages.Add("b");
                }
            })
            .Throws<NotSupportedException>();
        await Assert.That(log.ToString()).IsEqualTo("Insert 0 a | Insert 1 b");
    }

    /// <summary>Checks that disposing a subscription stops its reports.</summary>
    [Test]
    public async Task Disposing_the_subscription_stops_reports()
    {
        var messages = new SignalCollection<string>();
        var log = Subscribe(messages);
        messages.Add("a");

        log.Subscription!.Dispose();
        messages.Add("b");

        await Assert.That(log.ToString()).IsEqualTo("Insert 0 a");
    }

    /// <summary>Checks that each edit that changes the collection is recorded as one Invalidation Cause with the collection's identifier.</summary>
    [Test]
    public async Task Each_edit_is_recorded_as_an_invalidation_cause()
    {
        var messages = new SignalCollection<string>(["a", "b"]);
        using var causes = InvalidationCauseLog.Start(1024);

        messages.Add("c");
        using (messages.BeginBatch())
        {
            messages.Move(0, 1);
            messages[0] = "B";
        }

        messages[0] = "B";

        var recorded = causes.ToArray().Count(cause => cause.SignalId == messages.Id && cause.Reason == InvalidationReason.SignalWrite);
        await Assert.That(recorded).IsEqualTo(3);
    }

    /// <summary>Checks that edits from another thread wait in the Frame Queue and are applied and reported, in order, when it is drained.</summary>
    [Test]
    public async Task Edits_from_another_thread_are_reported_when_the_frame_queue_is_drained()
    {
        using var frames = new FrameQueue();
        var messages = new SignalCollection<string>(["a"]);
        var log = Subscribe(messages);

        RunOnThread(() =>
        {
            messages.Add("b");
            messages.Insert(0, "z");
            messages.Move(0, 2);
            messages[0] = "A";
            messages.RemoveAt(1);
        });
        var beforeDrain = $"{messages.Count} [{log}]";
        frames.Drain();

        await Assert.That(beforeDrain).IsEqualTo("1 []");
        await Assert.That(log.ToString()).IsEqualTo("Insert 1 b | Insert 0 z | Move 0->2 z | Replace 0 a->A | Remove 1 b");
        await Assert.That(string.Join(",", messages)).IsEqualTo("A,z");
    }

    /// <summary>Checks that a queued edit whose index is out of range when the queue is drained is discarded, and the other edits still apply.</summary>
    [Test]
    public async Task A_queued_edit_whose_index_is_no_longer_valid_is_discarded_when_drained()
    {
        using var frames = new FrameQueue();
        var messages = new SignalCollection<string>(["a", "b"]);
        var log = Subscribe(messages);

        RunOnThread(() =>
        {
            messages.RemoveAt(1);
            messages.Add("c");
        });
        messages.RemoveAt(1);
        frames.Drain();

        await Assert.That(log.ToString()).IsEqualTo("Remove 1 b | Insert 1 c");
        await Assert.That(string.Join(",", messages)).IsEqualTo("a,c");
    }

    /// <summary>Checks that a queued edit with a negative index throws on the thread that makes it.</summary>
    [Test]
    public async Task A_queued_edit_with_a_negative_index_throws_on_the_calling_thread()
    {
        using var frames = new FrameQueue();
        var messages = new SignalCollection<string>(["a"]);
        Exception? thrown = null;

        RunOnThread(() =>
        {
            try
            {
                messages.RemoveAt(-1);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                thrown = exception;
            }
        });

        await Assert.That(thrown).IsNotNull();
    }

    /// <summary>Checks that queueing edits from another thread and draining them allocate nothing once warmed up.</summary>
    [Test]
    public async Task Steady_state_queued_edits_and_drains_allocate_nothing()
    {
        using var frames = new FrameQueue();
        var numbers = new SignalCollection<int>([1, 2, 3, 4]);
        var counter = new Counter();
        using var subscription = numbers.Subscribe(counter, static (counter, change) => counter.Total += change.Index + 1);
        using var start = new SemaphoreSlim(0);
        using var finished = new SemaphoreSlim(0);
        const int Rounds = 4;
        var queued = new long[Rounds];
        var drained = new long[Rounds];
        var writer = new Thread(() =>
        {
            for (var round = 0; round < Rounds; round++)
            {
                start.Wait();
                queued[round] = MeasureQueuedEdits(numbers, 100);
                finished.Release();
            }
        });
        writer.Start();

        for (var round = 0; round < Rounds; round++)
        {
            start.Release();
            finished.Wait();
            drained[round] = MeasureDrain(frames);
        }

        writer.Join();

        await Assert.That(queued[Rounds - 1]).IsEqualTo(0L);
        await Assert.That(drained[Rounds - 1]).IsEqualTo(0L);
        await Assert.That(string.Join(",", numbers)).IsEqualTo("1,2,3,4");
        await Assert.That(counter.Total).IsGreaterThan(0L);
    }

    /// <summary>Checks that editing a subscribed Signal Collection, alone and in batches, allocates nothing once warmed up.</summary>
    [Test]
    public async Task Steady_state_edits_and_batches_allocate_nothing()
    {
        var numbers = new SignalCollection<int>([1, 2, 3, 4]);
        var counter = new Counter();
        using var subscription = numbers.Subscribe(counter, static (counter, change) => counter.Total += change.Index + 1);
        Edit(numbers, 100);

        var allocated = MeasureAllocations(numbers, 10_000);

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(counter.Total).IsGreaterThan(0L);
    }

    /// <summary>Measures the bytes allocated on this thread while editing a Signal Collection.</summary>
    /// <param name="numbers">The collection to edit.</param>
    /// <param name="count">The number of rounds of edits.</param>
    /// <returns>The allocated bytes.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long MeasureAllocations(SignalCollection<int> numbers, int count)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        Edit(numbers, count);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Measures the bytes allocated on this thread while making every kind of edit to <c>[1, 2, 3, 4]</c>, each round leaving it as it was once applied.</summary>
    /// <param name="numbers">The collection to edit.</param>
    /// <param name="count">The number of rounds of edits.</param>
    /// <returns>The allocated bytes.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long MeasureQueuedEdits(SignalCollection<int> numbers, int count)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < count; i++)
        {
            numbers.Insert(0, 9);
            numbers.RemoveAt(0);
            numbers.Move(0, 3);
            numbers.Move(3, 0);
            numbers[0] = 7;
            numbers[0] = 1;
            numbers.Add(5);
            numbers.RemoveAt(4);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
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

    /// <summary>Runs an action on a new thread and waits for it to finish.</summary>
    /// <param name="action">The action to run.</param>
    private static void RunOnThread(Action action)
    {
        var thread = new Thread(() => action());
        thread.Start();
        thread.Join();
    }

    /// <summary>Makes every kind of edit to a Signal Collection, alone and in a batch, and leaves it as it was.</summary>
    /// <param name="numbers">The collection to edit.</param>
    /// <param name="count">The number of rounds of edits.</param>
    private static void Edit(SignalCollection<int> numbers, int count)
    {
        for (var i = 0; i < count; i++)
        {
            numbers.Add(i);
            numbers.Move(0, 2);
            numbers[1] = numbers[1] + 1;
            numbers.RemoveAt(numbers.Count - 1);

            using (numbers.BeginBatch())
            {
                numbers.Insert(0, i);
                numbers.Move(2, 0);
                numbers[0] = numbers[0] - 1;
                numbers.RemoveAt(0);
            }
        }
    }

    /// <summary>Subscribes a new change log to a Signal Collection.</summary>
    /// <param name="collection">The collection to subscribe to.</param>
    /// <returns>The log, which records every reported change.</returns>
    private static ChangeLog Subscribe(SignalCollection<string> collection)
    {
        var log = new ChangeLog();
        log.Subscription = collection.Subscribe(log, static (log, change) => log.Add(change));
        return log;
    }

    /// <summary>Adds up a number for each change it receives.</summary>
    private sealed class Counter
    {
        /// <summary>Gets or sets the running total. The default is 0.</summary>
        public long Total { get; set; }
    }

    /// <summary>Records the changes a Signal Collection reports, one line per change.</summary>
    private sealed class ChangeLog
    {
        /// <summary>The recorded changes, formatted as text.</summary>
        private readonly List<string> _entries = [];

        /// <summary>Gets or sets the subscription that feeds the log. The default is <see langword="null"/>.</summary>
        public IDisposable? Subscription { get; set; }

        /// <summary>Records a change.</summary>
        /// <param name="change">The reported change.</param>
        public void Add(CollectionChange<string> change) =>
            _entries.Add(change.Kind switch
            {
                CollectionChangeKind.Insert => $"Insert {change.Index} {change.Item}",
                CollectionChangeKind.Remove => $"Remove {change.Index} {change.Item}",
                CollectionChangeKind.Move => $"Move {change.OldIndex}->{change.Index} {change.Item}",
                CollectionChangeKind.Replace => $"Replace {change.Index} {change.OldItem}->{change.Item}",
                _ => throw new ArgumentOutOfRangeException(nameof(change)),
            });

        /// <inheritdoc/>
        public override string ToString() => string.Join(" | ", _entries);
    }
}
