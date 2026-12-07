using Gooey;
using Gooey.Commands;
using Gooey.Components;
using Gooey.Testing;

/// <summary>Tests the Undo Stack through its public API: edits, Transactions, coalescing, the redo history, the Commands and the Environment.</summary>
public sealed class UndoStackTests
{
    /// <summary>Creates an edit that adds to a counter and takes it back.</summary>
    /// <param name="counter">The counter.</param>
    /// <param name="amount">What the edit adds.</param>
    /// <param name="label">The label of the edit.</param>
    /// <param name="key">The coalesce key of the edit.</param>
    /// <returns>The edit.</returns>
    private static UndoEdit Add(Counter counter, int amount = 1, string? label = null, object? key = null) =>
        new(() => counter.Value += amount, () => counter.Value -= amount, label, key);

    /// <summary>Checks that applying an edit makes it, and that undo and redo take it back and make it again.</summary>
    [Test]
    public async Task Undo_takes_an_edit_back_and_redo_makes_it_again()
    {
        var counter = new Counter();
        var stack = new UndoStack();

        stack.Apply(Add(counter, 5));
        var applied = counter.Value;
        var undone = stack.Undo();
        var afterUndo = counter.Value;
        var redone = stack.Redo();

        await Assert.That((applied, undone, afterUndo, redone, counter.Value)).IsEqualTo((5, true, 0, true, 5));
    }

    /// <summary>Checks that undo and redo report that they had nothing to do.</summary>
    [Test]
    public async Task Undo_and_redo_with_an_empty_history_return_false()
    {
        var stack = new UndoStack();

        await Assert.That(stack.Undo()).IsFalse();
        await Assert.That(stack.Redo()).IsFalse();
        await Assert.That((stack.CanUndo, stack.CanRedo)).IsEqualTo((false, false));
    }

    /// <summary>Checks that steps are undone newest first and redone in the order they were made.</summary>
    [Test]
    public async Task Steps_are_undone_newest_first_and_redone_oldest_first()
    {
        var log = new List<string>();
        var stack = new UndoStack();
        stack.Apply(new(() => log.Add("do a"), () => log.Add("undo a")));
        stack.Apply(new(() => log.Add("do b"), () => log.Add("undo b")));
        log.Clear();

        stack.Undo();
        stack.Undo();
        stack.Redo();
        stack.Redo();

        await Assert.That(string.Join(", ", log)).IsEqualTo("undo b, undo a, do a, do b");
    }

    /// <summary>Checks that a new edit clears the redo history.</summary>
    [Test]
    public async Task A_new_edit_clears_the_redo_history()
    {
        var counter = new Counter();
        var stack = new UndoStack();
        stack.Apply(Add(counter));
        stack.Undo();

        stack.Apply(Add(counter, 10));

        await Assert.That(stack.CanRedo).IsFalse();
        await Assert.That(stack.Redo()).IsFalse();
        await Assert.That(counter.Value).IsEqualTo(10);
    }

    /// <summary>Checks that a Transaction's edits are one undo step, undone last first.</summary>
    [Test]
    public async Task A_transaction_is_undone_as_one_step()
    {
        var counter = new Counter();
        var stack = new UndoStack();

        using (stack.BeginTransaction("Add three"))
        {
            stack.Apply(Add(counter));
            stack.Apply(Add(counter));
            stack.Apply(Add(counter));
        }

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(1);
        await Assert.That(stack.UndoHistory[0].Label).IsEqualTo("Add three");
        await Assert.That(stack.UndoHistory[0].EditCount).IsEqualTo(3);

        stack.Undo();

        await Assert.That(counter.Value).IsEqualTo(0);
    }

    /// <summary>Checks that nested Transactions make one step when the outermost ends.</summary>
    [Test]
    public async Task Nested_transactions_make_one_step_when_the_outermost_ends()
    {
        var counter = new Counter();
        var stack = new UndoStack();

        using (stack.BeginTransaction())
        {
            stack.Apply(Add(counter));
            using (stack.BeginTransaction())
                stack.Apply(Add(counter));

            await Assert.That(stack.UndoHistory.Count).IsEqualTo(0);
        }

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(1);
        await Assert.That(stack.UndoHistory[0].EditCount).IsEqualTo(2);
    }

    /// <summary>Checks that a Transaction with no edits leaves no step, and that it takes its label from its first edit when it has none.</summary>
    [Test]
    public async Task An_empty_transaction_leaves_no_step_and_an_unlabeled_one_takes_its_first_label()
    {
        var counter = new Counter();
        var stack = new UndoStack();

        using (stack.BeginTransaction())
        {
        }

        using (stack.BeginTransaction())
            stack.Apply(Add(counter, label: "Nudge"));

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(1);
        await Assert.That(stack.UndoHistory[0].Label).IsEqualTo("Nudge");
    }

    /// <summary>Checks that edits with the same key within the window are one step, and that the window is measured from the last edit.</summary>
    [Test]
    public async Task Edits_with_the_same_key_within_the_window_are_one_step()
    {
        var time = new ManualTimeProvider();
        var counter = new Counter();
        var stack = new UndoStack(time) { CoalesceWindow = TimeSpan.FromMilliseconds(500) };

        stack.Apply(Add(counter, key: "typing"));
        time.Advance(TimeSpan.FromMilliseconds(400));
        stack.Apply(Add(counter, key: "typing"));
        time.Advance(TimeSpan.FromMilliseconds(400));
        stack.Apply(Add(counter, key: "typing"));

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(1);

        stack.Undo();

        await Assert.That(counter.Value).IsEqualTo(0);
    }

    /// <summary>Checks that a gap past the window starts a new step.</summary>
    [Test]
    public async Task An_edit_after_the_window_starts_a_new_step()
    {
        var time = new ManualTimeProvider();
        var counter = new Counter();
        var stack = new UndoStack(time);
        stack.Apply(Add(counter, key: "typing"));

        time.Advance(TimeSpan.FromMilliseconds(501));
        stack.Apply(Add(counter, key: "typing"));

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(2);
    }

    /// <summary>Checks that a different key, or no key, starts a new step.</summary>
    [Test]
    public async Task An_edit_with_another_key_or_no_key_starts_a_new_step()
    {
        var counter = new Counter();
        var stack = new UndoStack(new ManualTimeProvider());

        stack.Apply(Add(counter, key: "typing"));
        stack.Apply(Add(counter, key: "nudging"));
        stack.Apply(Add(counter));
        stack.Apply(Add(counter));

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(4);
    }

    /// <summary>Checks that edits of an Agent join each other but not the user's.</summary>
    [Test]
    public async Task Edits_of_an_agent_join_each_other_but_not_the_users()
    {
        var counter = new Counter();
        var stack = new UndoStack(new ManualTimeProvider());

        stack.Apply(Add(counter, key: "typing"));
        stack.Apply(Add(counter, key: "typing"), agent: "Claude");
        stack.Apply(Add(counter, key: "typing"), agent: "Claude");
        stack.Apply(Add(counter, key: "typing"));

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(3);
    }

    /// <summary>Checks that an edit made after an undo and redo does not join the step that came back.</summary>
    [Test]
    public async Task An_edit_does_not_join_a_step_that_was_undone_and_redone()
    {
        var counter = new Counter();
        var stack = new UndoStack(new ManualTimeProvider());
        stack.Apply(Add(counter, key: "typing"));
        stack.Undo();
        stack.Redo();

        stack.Apply(Add(counter, key: "typing"));

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(2);
    }

    /// <summary>Checks that an edit in a Transaction does not coalesce with an edit before it.</summary>
    [Test]
    public async Task A_transaction_never_joins_an_earlier_step()
    {
        var counter = new Counter();
        var stack = new UndoStack(new ManualTimeProvider());
        stack.Apply(Add(counter, key: "typing"));

        using (stack.BeginTransaction())
            stack.Apply(Add(counter, key: "typing"));

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(2);
    }

    /// <summary>Checks that an Agent's edits are on the same stack and name the Agent, and that the user's edits do not.</summary>
    [Test]
    public async Task An_agents_edits_are_recorded_on_the_same_stack_with_its_name()
    {
        var counter = new Counter();
        var stack = new UndoStack();

        stack.Apply(Add(counter));
        stack.Apply(Add(counter), agent: "Claude");
        using (stack.BeginTransaction("Tidy", agent: "Claude"))
            stack.Apply(Add(counter));

        await Assert.That(string.Join(", ", stack.UndoHistory.Select(static entry => entry.Agent ?? "user"))).IsEqualTo("user, Claude, Claude");
    }

    /// <summary>Checks that the Commands undo and redo through a registry.</summary>
    [Test]
    public async Task The_edit_undo_and_edit_redo_commands_walk_the_history()
    {
        var counter = new Counter();
        var stack = new UndoStack();
        var registry = new CommandRegistry();
        stack.RegisterCommands(registry);
        stack.Apply(Add(counter, 3));

        registry.Invoke("edit.undo", new(new Dictionary<string, object?>()));
        var afterUndo = counter.Value;
        registry.Invoke("edit.redo", new(new Dictionary<string, object?>()));

        await Assert.That((afterUndo, counter.Value)).IsEqualTo((0, 3));
        await Assert.That(registry.TryGetDescriptor("edit.undo", out var descriptor)).IsTrue();
        await Assert.That(descriptor!.Risk).IsEqualTo(CommandRisk.Reversible);
    }

    /// <summary>Checks that every view that reads the stack from the Environment shares one history.</summary>
    [Test]
    public async Task Every_view_that_reads_the_stack_from_the_environment_shares_one_history()
    {
        var counter = new Counter();
        var environment = EnvironmentValues.Empty.With(new UndoStack());

        environment.Get<UndoStack>().Apply(Add(counter));
        var seen = environment.Get<UndoStack>().CanUndo;

        await Assert.That(seen).IsTrue();
    }

    /// <summary>Checks that the stack reports each change of its history.</summary>
    [Test]
    public async Task The_stack_raises_changed_for_each_change_of_its_history()
    {
        var counter = new Counter();
        var stack = new UndoStack();
        var changes = 0;
        stack.Changed += (_, _) => changes++;

        stack.Apply(Add(counter));
        stack.Undo();
        stack.Redo();

        await Assert.That(changes).IsEqualTo(3);
    }

    /// <summary>Checks that an edit cannot be applied, or a Transaction started, while an undo runs.</summary>
    [Test]
    public async Task An_edit_applied_while_an_undo_runs_is_refused()
    {
        var stack = new UndoStack();
        stack.Apply(new(() => { }, () => stack.Apply(new(() => { }, () => { }))));

        await Assert.That(() => stack.Undo()).Throws<InvalidOperationException>();
        await Assert.That(stack.CanUndo).IsTrue();
    }

    /// <summary>Checks that undo does nothing while a Transaction is open.</summary>
    [Test]
    public async Task Undo_does_nothing_while_a_transaction_is_open()
    {
        var counter = new Counter();
        var stack = new UndoStack();
        stack.Apply(Add(counter));

        using var transaction = stack.BeginTransaction();

        await Assert.That(stack.Undo()).IsFalse();
        await Assert.That(counter.Value).IsEqualTo(1);
    }

    /// <summary>Checks that disposing a Transaction twice does not end the one around it.</summary>
    [Test]
    public async Task Disposing_a_transaction_twice_does_not_end_the_outer_one()
    {
        var counter = new Counter();
        var stack = new UndoStack();

        using (stack.BeginTransaction())
        {
            var inner = stack.BeginTransaction();
            inner.Dispose();
            inner.Dispose();
            stack.Apply(Add(counter));
            stack.Apply(Add(counter));

            await Assert.That(stack.UndoHistory.Count).IsEqualTo(0);
        }

        await Assert.That(stack.UndoHistory.Count).IsEqualTo(1);
    }

    /// <summary>Checks that an edit inside a Transaction takes the Transaction's Agent, and that another Agent is refused.</summary>
    [Test]
    public async Task An_edit_in_a_transaction_takes_its_agent_and_another_agent_is_refused()
    {
        var counter = new Counter();
        var stack = new UndoStack();

        using (stack.BeginTransaction("Tidy", agent: "Claude"))
        {
            stack.Apply(Add(counter));
            stack.Apply(Add(counter), agent: "Claude");

            await Assert.That(() => stack.Apply(Add(counter), agent: "Other")).Throws<ArgumentException>();
            await Assert.That(() => stack.BeginTransaction(agent: "Other")).Throws<ArgumentException>();
        }

        await Assert.That(stack.UndoHistory[0].Agent).IsEqualTo("Claude");
        await Assert.That(stack.UndoHistory[0].EditCount).IsEqualTo(2);
    }

    /// <summary>Checks that an edit cannot apply edits from its own Do.</summary>
    [Test]
    public async Task An_edit_applied_from_within_do_is_refused()
    {
        var stack = new UndoStack();
        var counter = new Counter();

        await Assert.That(() => stack.Apply(new(() => stack.Apply(Add(counter)), () => { }))).Throws<InvalidOperationException>();
        await Assert.That(stack.CanUndo).IsFalse();
    }

    /// <summary>Checks that a negative coalesce window and a missing action are refused.</summary>
    [Test]
    public async Task Invalid_arguments_are_refused()
    {
        var stack = new UndoStack();

        await Assert.That(() => stack.CoalesceWindow = TimeSpan.FromMilliseconds(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => stack.Apply(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => stack.Apply(new(null!, () => { }))).Throws<ArgumentNullException>();
    }

    /// <summary>Checks that the stack allocates nothing to undo and redo a step after warm-up.</summary>
    [Test]
    public async Task Undoing_and_redoing_allocate_nothing()
    {
        var counter = new Counter();
        var stack = new UndoStack();
        stack.Apply(Add(counter));
        for (var i = 0; i < 1000; i++)
        {
            stack.Undo();
            stack.Redo();
        }

        // The smallest of several rounds, because the runtime can allocate a few kilobytes of its own in one round, while a real allocation shows in every round.
        var allocated = long.MaxValue;
        for (var round = 0; round < 5; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 20_000; i++)
            {
                stack.Undo();
                stack.Redo();
            }

            allocated = Math.Min(allocated, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>A mutable number that edits change.</summary>
    private sealed class Counter
    {
        /// <summary>Gets or sets the number.</summary>
        public int Value { get; set; }
    }
}
