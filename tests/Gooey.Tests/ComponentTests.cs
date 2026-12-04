using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a function Component runs once per mount, builds Elements and cleans up when its Element is removed.</summary>
public sealed class ComponentTests
{
    /// <summary>Checks that a mounted Component draws what it builds from its props, and that nothing is left after it is unmounted.</summary>
    [Test]
    public async Task A_mounted_component_draws_what_it_builds_until_it_is_unmounted()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        var card = headless.Window.Mount(Card, new CardProps(1f, "Hello"));
        headless.RenderFrames();
        var mounted = gpu.LastFrame;
        card.Remove();
        headless.RenderFrames();

        await Assert.That(Positions(mounted)).IsEqualTo("1");
        await Assert.That(mounted.GlyphRuns.Length).IsEqualTo(1);
        await Assert.That(gpu.LastFrame.Quads.Length).IsEqualTo(0);
        await Assert.That(gpu.LastFrame.GlyphRuns.Length).IsEqualTo(0);
    }

    /// <summary>Checks that a Component does not run again when something it built changes.</summary>
    [Test]
    public async Task A_component_runs_once_per_mount()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var color = new Signal<Color>(Color.Black);
        var runs = 0;

        headless.Window.Mount(
            (setup, fill) =>
            {
                runs++;
                var box = setup.AddBox(At(1f), fill.Value);
                fill.Subscribe(new Painter(box), static (painter, value) => painter.Paint(value));

                return box;
            },
            color);
        headless.RenderFrames();
        color.Value = Color.White;
        headless.RenderFrames();

        await Assert.That(runs).IsEqualTo(1);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that a record can be a Component.</summary>
    [Test]
    public async Task A_record_can_be_a_component()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        headless.Window.Mount(new Marker(Color.White).Build, 7f);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("7");
    }

    /// <summary>Checks that a Component mounts child Components, and puts the children its caller passed where it chooses.</summary>
    [Test]
    public async Task A_component_composes_child_components_and_children_from_its_caller()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        headless.Window.Mount(Panel, new PanelProps(Children: static parent => parent.Mount(new Marker(Color.White).Build, 3f)));
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("1,2,3,4");
    }

    /// <summary>Checks that unmounting cleans up the whole subtree once, children before parents, and each Component in reverse order of registration.</summary>
    [Test]
    public async Task Unmounting_cleans_up_children_before_parents_exactly_once()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        List<string> log = [];
        var tree = headless.Window.Mount(Logged, new LoggedProps(log, "parent", [new("first", [new("grandchild", [])]), new("second", [])]));

        tree.Remove();
        headless.Window.Close();

        await Assert.That(string.Join(',', log)).IsEqualTo("grandchild b,grandchild a,first b,first a,second b,second a,parent b,parent a");
    }

    /// <summary>Checks that removing an Element above a Component unmounts it.</summary>
    [Test]
    public async Task Removing_an_element_above_a_component_unmounts_it()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        List<string> log = [];
        var parent = headless.Window.AddBox(At(0f), Color.Black);
        parent.Mount(Logged, new LoggedProps(log, "inside", []));

        parent.Remove();

        await Assert.That(string.Join(',', log)).IsEqualTo("inside b,inside a");
    }

    /// <summary>Checks that a Component whose Element is the one a child Component built cleans up after that child.</summary>
    [Test]
    public async Task A_component_that_returns_a_child_component_cleans_up_after_it()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        List<string> log = [];
        var element = headless.Window.Mount(
            static (setup, log) =>
            {
                setup.OnCleanup(() => log.Add("wrapper"));

                return setup.Mount(Logged, new LoggedProps(log, "wrapped", []));
            },
            log);

        element.Remove();

        await Assert.That(string.Join(',', log)).IsEqualTo("wrapped b,wrapped a,wrapper");
    }

    /// <summary>Checks that closing the window unmounts every Component.</summary>
    [Test]
    public async Task Closing_the_window_unmounts_every_component()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        List<string> log = [];
        headless.Window.Mount(Logged, new LoggedProps(log, "one", []));
        headless.Window.Mount(Logged, new LoggedProps(log, "two", []));

        headless.Window.Close();

        await Assert.That(string.Join(',', log)).IsEqualTo("one b,one a,two b,two a");
    }

    /// <summary>Checks that a cleanup that throws does not keep the others from running, or the Elements from being removed.</summary>
    [Test]
    public async Task A_cleanup_that_throws_does_not_stop_the_others()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var cleaned = false;
        var element = headless.Window.Mount(
            (setup, _) =>
            {
                setup.OnCleanup(() => cleaned = true);
                setup.OnCleanup(static () => throw new NotSupportedException("broken cleanup"));

                return setup.AddBox(At(1f), Color.Black);
            },
            0);

        await Assert.That(() => element.Remove()).Throws<NotSupportedException>();
        headless.RenderFrames();

        await Assert.That(cleaned).IsTrue();
        await Assert.That(gpu.LastFrame.Quads.Length).IsEqualTo(0);
    }

    /// <summary>Checks that a subscription made during setup keeps working while mounted, even when nothing else holds its target, and ends at unmount.</summary>
    [Test]
    public async Task A_subscription_made_during_setup_lasts_as_long_as_the_component()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var count = new Signal<int>(0);
        var items = new SignalCollection<int>();
        List<string> log = [];
        var element = headless.Window.Mount(Listener, new ListenerProps(count, items, log));

        GC.Collect();
        count.Value = 1;
        items.Add(2);
        element.Remove();
        count.Value = 3;
        items.Add(4);

        await Assert.That(string.Join(',', log)).IsEqualTo("count 1,item");
    }

    /// <summary>Checks that unmounting a Component while a Signal notifies its subscribers stops the notifications still to come.</summary>
    [Test]
    public async Task A_component_unmounted_during_a_notification_is_not_notified()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var count = new Signal<int>(0);
        List<string> log = [];
        var remover = new Remover();
        using var first = count.Subscribe(remover, static (remover, _) => remover.Element.Remove());
        remover.Element = headless.Window.Mount(Listener, new ListenerProps(count, new SignalCollection<int>(), log));

        count.Value = 1;

        await Assert.That(log).IsEmpty();
    }

    /// <summary>Checks that a Component that throws during setup leaves no Elements, subscriptions or cleanup behind.</summary>
    [Test]
    public async Task A_component_that_throws_during_setup_leaves_nothing_behind()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var count = new Signal<int>(0);
        List<string> log = [];
        var props = new ListenerProps(count, new SignalCollection<int>(), log);

        await Assert.That(() => headless.Window.Mount(Broken, props)).Throws<NotSupportedException>();
        count.Value = 1;
        headless.RenderFrames();

        await Assert.That(string.Join(',', log)).IsEqualTo("child b,child a,parent");
        await Assert.That(gpu.LastFrame.Quads.Length).IsEqualTo(0);
    }

    /// <summary>Checks that a Component must return the one Element it added, and leaves nothing behind otherwise.</summary>
    [Test]
    public async Task A_component_must_return_the_one_element_it_added()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        Element outside = headless.Window.AddBox(At(9f), Color.Black);

        await Assert
            .That(() => headless.Window.Mount(
                static (setup, _) =>
                {
                    setup.AddBox(At(1f), Color.Black);

                    return setup.AddBox(At(2f), Color.Black);
                },
                0))
            .Throws<InvalidOperationException>();
        await Assert.That(() => headless.Window.Mount(static (_, element) => element, outside)).Throws<InvalidOperationException>();
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("9");
    }

    /// <summary>Checks that a setup cannot be used after its Component has run.</summary>
    [Test]
    public async Task A_setup_cannot_be_used_after_the_component_has_run()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        ComponentSetup? kept = null;
        headless.Window.Mount(
            (setup, _) =>
            {
                kept = setup;

                return setup.AddBox(At(1f), Color.Black);
            },
            0);

        await Assert.That(() => kept!.AddBox(At(2f), Color.Black)).Throws<InvalidOperationException>();
        await Assert.That(() => kept!.OnCleanup(static () => { })).Throws<InvalidOperationException>();
    }

    /// <summary>Helper: a Component with a Box and a Text on it.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The props.</param>
    /// <returns>The Box.</returns>
    private static Element Card(ComponentSetup setup, CardProps props)
    {
        var box = setup.AddBox(At(props.X), Color.Black);
        box.AddText(new Point(0f, 0f), props.Title, new Font("Segoe UI", 16f), Color.White);

        return box;
    }

    /// <summary>Helper: a Component that mounts child Components around the children of its caller.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The props.</param>
    /// <returns>The root Box.</returns>
    private static Element Panel(ComponentSetup setup, PanelProps props)
    {
        var root = setup.AddBox(At(1f), Color.Black);
        root.Mount(new Marker(Color.White).Build, 2f);
        props.Children(root);
        root.Mount(new Marker(Color.White).Build, 4f);

        return root;
    }

    /// <summary>Helper: a Component that mounts its children and logs two cleanups.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The props.</param>
    /// <returns>The root Box.</returns>
    private static Element Logged(ComponentSetup setup, LoggedProps props)
    {
        setup.OnCleanup(() => props.Log.Add($"{props.Name} a"));
        var root = setup.AddBox(At(0f), Color.Black);
        foreach (var child in props.Children)
            root.Mount(Logged, new LoggedProps(props.Log, child.Name, child.Children));
        setup.OnCleanup(() => props.Log.Add($"{props.Name} b"));

        return root;
    }

    /// <summary>Helper: a Component that logs the changes of a Signal and a Signal Collection through a target only the subscriptions use.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The props.</param>
    /// <returns>The root Box.</returns>
    private static Element Listener(ComponentSetup setup, ListenerProps props)
    {
        var target = new LogTarget(props.Log);
        props.Count.Subscribe(target, static (target, value) => target.Log.Add($"count {value}"));
        props.Items.Subscribe(target, static (target, _) => target.Log.Add("item"));

        return setup.AddBox(At(5f), Color.Black);
    }

    /// <summary>Helper: a Component that mounts others, subscribes, and then throws.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The props.</param>
    /// <returns>Nothing, because it throws.</returns>
    private static Element Broken(ComponentSetup setup, ListenerProps props)
    {
        var box = setup.AddBox(At(1f), Color.Black);
        box.Mount(Listener, props);
        setup.Mount(Logged, new LoggedProps(props.Log, "child", []));
        setup.OnCleanup(() => props.Log.Add("parent"));

        throw new NotSupportedException("broken setup");
    }

    /// <summary>Helper: gets a one-pixel rectangle that a test recognizes by its horizontal position.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect At(float x) => new(x, 0f, 1f, 1f);

    /// <summary>Helper: lists the horizontal positions of a frame's quads, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The positions, separated by commas.</returns>
    private static string Positions(FramePacket frame) => string.Join(',', frame.Quads.ToArray().Select(static quad => quad.Bounds.X));

    /// <summary>Helper: the props of <see cref="Card"/>.</summary>
    /// <param name="X">The position.</param>
    /// <param name="Title">The text.</param>
    private sealed record CardProps(float X, string Title);

    /// <summary>Helper: the props of <see cref="Panel"/>.</summary>
    /// <param name="Children">Adds the children of the caller to a parent.</param>
    private sealed record PanelProps(Action<Element> Children);

    /// <summary>Helper: a name and the children below it.</summary>
    /// <param name="Name">The name.</param>
    /// <param name="Children">The children.</param>
    private sealed record Node(string Name, Node[] Children);

    /// <summary>Helper: the props of <see cref="Logged"/>.</summary>
    /// <param name="Log">Where cleanups are logged.</param>
    /// <param name="Name">The name to log.</param>
    /// <param name="Children">The children to mount.</param>
    private sealed record LoggedProps(List<string> Log, string Name, Node[] Children);

    /// <summary>Helper: the props of <see cref="Listener"/>.</summary>
    /// <param name="Count">The Signal.</param>
    /// <param name="Items">The Signal Collection.</param>
    /// <param name="Log">Where changes are logged.</param>
    private sealed record ListenerProps(Signal<int> Count, SignalCollection<int> Items, List<string> Log);

    /// <summary>Helper: a record Component, which takes the horizontal position as its props.</summary>
    /// <param name="Fill">The fill of its Box.</param>
    private sealed record Marker(Color Fill)
    {
        /// <summary>Builds the Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="x">The position.</param>
        /// <returns>The Box.</returns>
        public Element Build(ComponentSetup setup, float x) => setup.AddBox(At(x), Fill);
    }

    /// <summary>Helper: the target of a subscription that recolors a Box.</summary>
    /// <param name="box">The Box.</param>
    private sealed class Painter(Box box)
    {
        /// <summary>Changes the fill of the Box.</summary>
        /// <param name="color">The color.</param>
        public void Paint(Color color) => box.Fill = color;
    }

    /// <summary>Helper: the target of the subscriptions of <see cref="Listener"/>.</summary>
    /// <param name="Log">Where changes are logged.</param>
    private sealed record LogTarget(List<string> Log);

    /// <summary>Helper: holds the Element a subscription removes.</summary>
    private sealed class Remover
    {
        /// <summary>Gets or sets the Element.</summary>
        public Element Element { get; set; }
    }
}
