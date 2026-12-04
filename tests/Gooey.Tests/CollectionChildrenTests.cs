using System.Runtime.Versioning;
using System.Text;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Component shows one child Component for each item of a Signal Collection, and that each edit changes only the children it concerns.</summary>
/// <remarks>
/// <para>
/// Each row draws a Box and a Text at the horizontal position of its item, so a draw list reads as the items in draw
/// order, such as <c>Q1 T1 Q2 T2</c>.
/// </para>
/// </remarks>
public sealed class CollectionChildrenTests
{
    /// <summary>The font of the Texts of the rows.</summary>
    private static readonly Font _font = new("Segoe UI", 16f);

    /// <summary>Checks that every item the collection holds at mount gets one child, in order.</summary>
    [Test]
    public async Task Each_item_gets_one_child_in_order()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3]);
        var rows = new Rows();

        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q1 T1 Q2 T2 Q3 T3");
        await Assert.That(rows.Log).IsEqualTo("+1 +2 +3");
    }

    /// <summary>Checks that an insert runs and shapes one child only, at the place of its item.</summary>
    /// <param name="index">The index the item is inserted at.</param>
    /// <param name="expected">The draw list after the insert.</param>
    [Test]
    [Arguments(0, "Q9 T9 Q1 T1 Q2 T2")]
    [Arguments(1, "Q1 T1 Q9 T9 Q2 T2")]
    [Arguments(2, "Q1 T1 Q2 T2 Q9 T9")]
    public async Task An_insert_mounts_one_child_at_the_place_of_its_item(int index, string expected)
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();
        rows.Clear();

        items.Insert(index, 9);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo(expected);
        await Assert.That(rows.Log).IsEqualTo("+9");
        await Assert.That(LastFrame(headless).ShapedTextElements).IsEqualTo(1);
    }

    /// <summary>Checks that a removal unmounts one child, runs its cleanup and leaves the others alone.</summary>
    [Test]
    public async Task A_removal_unmounts_one_child_and_runs_its_cleanup()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();
        rows.Clear();

        items.RemoveAt(1);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q1 T1 Q3 T3");
        await Assert.That(rows.Log).IsEqualTo("-2");
        await Assert.That(LastFrame(headless).ShapedTextElements).IsEqualTo(0);
    }

    /// <summary>Checks that a move reorders one child without running or shaping anything.</summary>
    /// <param name="from">The index of the moved item.</param>
    /// <param name="to">The index it moves to.</param>
    /// <param name="expected">The draw list after the move.</param>
    [Test]
    [Arguments(0, 2, "Q2 T2 Q3 T3 Q1 T1 Q4 T4")]
    [Arguments(0, 3, "Q2 T2 Q3 T3 Q4 T4 Q1 T1")]
    [Arguments(3, 0, "Q4 T4 Q1 T1 Q2 T2 Q3 T3")]
    [Arguments(2, 1, "Q1 T1 Q3 T3 Q2 T2 Q4 T4")]
    public async Task A_move_reorders_a_child_without_running_it_again(int from, int to, string expected)
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3, 4]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();
        rows.Clear();

        items.Move(from, to);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo(expected);
        await Assert.That(rows.Log).IsEqualTo("");
        await Assert.That(LastFrame(headless).ShapedTextElements).IsEqualTo(0);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that replacing an item unmounts its child and mounts one for the new item in the same place.</summary>
    [Test]
    public async Task A_replaced_item_gets_a_new_child_in_the_same_place()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();
        rows.Clear();

        items[1] = 9;
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q1 T1 Q9 T9 Q3 T3");
        await Assert.That(rows.Log).IsEqualTo("-2 +9");
        await Assert.That(LastFrame(headless).ShapedTextElements).IsEqualTo(1);
    }

    /// <summary>Checks that clearing and refilling the collection in a batch replaces every child, in one frame.</summary>
    [Test]
    public async Task A_reset_unmounts_every_child_and_mounts_the_new_items()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();
        rows.Clear();

        using (items.BeginBatch())
        {
            items.Clear();
            items.Add(8);
            items.Add(9);
        }

        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q8 T8 Q9 T9");
        await Assert.That(rows.Log).IsEqualTo("-2 -1 +8 +9");
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that the children of a collection, and those of a Group, read the values the Component above them provided.</summary>
    [Test]
    public async Task Children_of_a_collection_and_of_a_group_read_what_the_component_provided()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var items = new SignalCollection<int>([1]);
        List<string> read = [];
        Component<int> row = (setup, item) =>
        {
            read.Add(setup.Environment.Get<string>() + item);

            return setup.AddGroup();
        };

        headless.Window.Mount(
            (setup, _) =>
            {
                setup.Provide("each");

                return setup.MountEach(items, row);
            },
            0);
        headless.Window.Mount(
            (setup, _) =>
            {
                setup.Provide("group");
                var group = setup.AddGroup();
                group.Mount(row, 2);

                return group;
            },
            0);
        items.Add(3);

        await Assert.That(string.Join(' ', read)).IsEqualTo("each1 group2 each3");
    }

    /// <summary>Checks that edits made on another thread change nothing until the next frame, which applies them in order.</summary>
    [Test]
    public async Task Edits_from_another_thread_take_effect_at_the_next_frame_in_order()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();
        rows.Clear();

        var writer = new Thread(() =>
        {
            items.Add(4);
            items.Move(3, 0);
            items.RemoveAt(2);
            items.Insert(1, 5);
        });
        writer.Start();
        writer.Join();
        var beforeFrame = rows.Log;
        headless.RenderFrames();

        await Assert.That(beforeFrame).IsEqualTo("");
        await Assert.That(rows.Log).IsEqualTo("+4 -2 +5");
        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q4 T4 Q5 T5 Q1 T1 Q3 T3");
    }

    /// <summary>Checks that unmounting the Component that shows a collection unmounts every child once and ends its subscription.</summary>
    [Test]
    public async Task Unmounting_the_owner_unmounts_every_child_and_ends_its_subscription()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2]);
        var rows = new Rows();
        var owner = headless.Window.Mount(
            (setup, items) =>
            {
                var box = setup.AddBox(At(7f), Color.Black);
                box.MountEach(items, rows.Build);

                return box;
            },
            items);
        headless.RenderFrames();
        rows.Clear();

        owner.Remove();
        items.Add(3);
        headless.RenderFrames();

        await Assert.That(rows.Log).IsEqualTo("-1 -2");
        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("");
    }

    /// <summary>Checks that the children stay between the siblings around them, whatever is edited.</summary>
    [Test]
    public async Task The_children_stay_between_the_siblings_around_them()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>();
        var rows = new Rows();
        headless.Window.Mount(
            (setup, items) =>
            {
                var box = setup.AddBox(At(20f), Color.Black);
                box.AddBox(At(21f), Color.Black);
                box.MountEach(items, rows.Build);
                box.AddBox(At(22f), Color.Black);

                return box;
            },
            items);

        items.Add(1);
        items.Add(2);
        items.Move(1, 0);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q20 Q41 Q22 T22 Q21 T21 Q42");
    }

    /// <summary>Checks that a Component can return the Element that holds the children, and remove them all by being unmounted.</summary>
    [Test]
    public async Task A_component_can_be_nothing_but_the_children_of_a_collection()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1]);
        var rows = new Rows();

        var list = headless.Window.Mount((setup, items) => setup.MountEach(items, rows.Build), items);
        items.Add(2);
        headless.RenderFrames();
        var shown = Draw(gpu.LastFrame);
        list.Remove();
        headless.RenderFrames();

        await Assert.That(shown).IsEqualTo("Q1 T1 Q2 T2");
        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("");
        await Assert.That(rows.Log).IsEqualTo("+1 +2 -1 -2");
    }

    /// <summary>Checks that every edit is recorded as an Invalidation Cause carrying the identifier of the collection.</summary>
    [Test]
    public async Task Each_change_is_an_invalidation_cause()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2]);
        headless.Window.MountEach(items, new Rows().Build);
        using var log = InvalidationCauseLog.Start(64);

        items.Add(3);
        items.Move(2, 0);
        items[0] = 4;
        items.RemoveAt(0);
        items.Clear();

        var writes = log.ToArray().Where(static cause => cause.Reason == InvalidationReason.SignalWrite).ToArray();
        await Assert.That(writes.Length).IsEqualTo(6);
        await Assert.That(writes.All(cause => cause.SignalId == items.Id)).IsTrue();
    }

    /// <summary>Checks that edits a child makes to the collection while it is mounted leave the children in the order of the items.</summary>
    [Test]
    public async Task A_child_that_edits_the_collection_while_it_mounts_keeps_the_order()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2]);
        var rows = new Rows
        {
            Mounted = item =>
            {
                if (item == 1)
                    items.Insert(0, 3);
                else if (item == 4)
                    items.Add(5);
            },
        };

        headless.Window.MountEach(items, rows.Build);
        items.Add(4);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q3 T3 Q1 T1 Q2 T2 Q4 T4 Q5 T5");
        await Assert.That(rows.Log).IsEqualTo("+1 +2 +3 +4 +5");
    }

    /// <summary>Checks that children mounted while a batch is open show each item once when the batch ends.</summary>
    [Test]
    public async Task Children_mounted_during_a_batch_show_each_item_once()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1]);
        var rows = new Rows();

        using (items.BeginBatch())
        {
            items.Add(2);
            headless.Window.MountEach(items, rows.Build);
            items.Add(3);
        }

        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q1 T1 Q2 T2 Q3 T3");
        await Assert.That(rows.Log).IsEqualTo("+1 +2 +3");
    }

    /// <summary>Checks that a child that fails to mount leaves its item without a child, and every other child in step with the items.</summary>
    [Test]
    public async Task A_child_that_fails_to_mount_leaves_the_others_in_step()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1]);
        var rows = new Rows
        {
            Mounted = static item =>
            {
                if (item == 2)
                    throw new NotSupportedException("broken row");
            },
        };
        headless.Window.MountEach(items, rows.Build);

        await Assert
            .That(() =>
            {
                using (items.BeginBatch())
                {
                    items.Add(2);
                    items.Add(3);
                }
            })
            .Throws<NotSupportedException>();
        items.Move(2, 0);
        items.Move(2, 1);
        items.RemoveAt(1);
        headless.RenderFrames();

        await Assert.That(string.Join(',', items)).IsEqualTo("3,1");
        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q3 T3 Q1 T1");
    }

    /// <summary>Checks that a replaced child whose cleanup throws is still followed by the child of the new item.</summary>
    [Test]
    public async Task A_cleanup_that_throws_does_not_lose_the_replacement()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2]);
        var rows = new Rows();
        headless.Window.MountEach(
            items,
            (setup, item) =>
            {
                if (item == 1)
                    setup.OnCleanup(static () => throw new NotSupportedException("broken cleanup"));

                return rows.Build(setup, item);
            });

        await Assert.That(() => items[0] = 3).Throws<NotSupportedException>();
        items.Move(0, 1);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q2 T2 Q3 T3");
    }

    /// <summary>Checks that a child removed through its own Element stays away, while edits around it still land in place.</summary>
    [Test]
    public async Task A_child_removed_on_its_own_does_not_disturb_the_others()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);

        rows.Elements[2].Remove();
        items.Insert(1, 4);
        items.Move(2, 0);
        items.Move(0, 3);
        items.RemoveAt(3);
        headless.RenderFrames();

        await Assert.That(Draw(gpu.LastFrame)).IsEqualTo("Q1 T1 Q4 T4 Q3 T3");
    }

    /// <summary>Checks that moving children over and over allocates nothing.</summary>
    [Test]
    public async Task Moving_children_allocates_nothing()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3]);
        headless.Window.MountEach(items, new Rows().Build);
        MoveAround(items, 1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        MoveAround(items, 10_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Checks that frames after inserts, removals, moves and a reset allocate nothing on either thread.</summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task Frames_after_changes_allocate_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
        var items = new SignalCollection<int>([1, 2, 3]);
        var rows = new Rows();
        headless.Window.MountEach(items, rows.Build);
        headless.RenderFrames();
        items.Insert(1, 4);
        headless.RenderFrames();
        items.Move(0, 3);
        headless.RenderFrames();
        items.RemoveAt(0);
        headless.RenderFrames();
        using (items.BeginBatch())
        {
            items.Clear();
            items.Add(5);
            items.Add(6);
        }

        headless.RenderFrames();

        for (var i = 1; i <= 10; i++)
        {
            headless.Window.Background = new Color(i / 10f, 0f, 0f);
            headless.RenderFrames();
        }

        var frames = new FrameRecord[16];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(count - 5, 5).ToArray();

        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: moves the first item to the end and back, a number of times.</summary>
    /// <param name="items">The collection.</param>
    /// <param name="times">The number of times.</param>
    private static void MoveAround(SignalCollection<int> items, int times)
    {
        for (var i = 0; i < times; i++)
        {
            items.Move(0, 2);
            items.Move(2, 0);
        }
    }

    /// <summary>Helper: gets the record of the frame presented last.</summary>
    /// <param name="headless">The window.</param>
    /// <returns>The record.</returns>
    private static FrameRecord LastFrame(HeadlessWindow headless)
    {
        var frames = new FrameRecord[1];
        headless.Timeline.CopyRecent(frames);

        return frames[0];
    }

    /// <summary>Helper: gets a one-pixel rectangle that a test recognizes by its horizontal position.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect At(float x) => new(x, 0f, 1f, 1f);

    /// <summary>Helper: lists the quads and Glyph Runs of a frame in draw order, each by its horizontal position.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The entries, such as <c>Q1 T1</c>, separated by spaces.</returns>
    private static string Draw(FramePacket frame)
    {
        var quads = frame.Quads.Span;
        var runs = frame.GlyphRuns.Span;
        List<string> entries = [];
        var run = 0;
        for (var quad = 0; quad <= quads.Length; quad++)
        {
            while (run < runs.Length && runs[run].QuadIndex == quad)
                entries.Add($"T{MathF.Round(frame.Glyphs.Span[runs[run++].Start].X)}");

            if (quad < quads.Length)
                entries.Add($"Q{quads[quad].Bounds.X}");
        }

        return string.Join(' ', entries);
    }

    /// <summary>Helper: a Component for one item, which logs when it runs and when it is cleaned up.</summary>
    private sealed class Rows
    {
        /// <summary>The runs and cleanups so far.</summary>
        private readonly StringBuilder _log = new();

        /// <summary>Gets the runs, as <c>+item</c>, and the cleanups, as <c>-item</c>, in order.</summary>
        public string Log => _log.ToString().TrimEnd();

        /// <summary>Gets the Element built last for each item.</summary>
        public Dictionary<int, Element> Elements { get; } = [];

        /// <summary>Gets what each row does when it has built its Elements. The default is nothing.</summary>
        public Action<int>? Mounted { get; init; }

        /// <summary>Forgets what was logged.</summary>
        public void Clear() => _log.Clear();

        /// <summary>Builds the row of an item: a Box at the horizontal position of the item, with a Text in its corner.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="item">The item.</param>
        /// <returns>The Box.</returns>
        public Element Build(ComponentSetup setup, int item)
        {
            _log.Append($"+{item} ");
            setup.OnCleanup(() => _log.Append($"-{item} "));
            var box = setup.AddBox(At(item), Color.Black);
            box.AddText(new Point(0f, 0f), "1", _font, Color.White);
            Elements[item] = box;
            Mounted?.Invoke(item);

            return box;
        }
    }
}
