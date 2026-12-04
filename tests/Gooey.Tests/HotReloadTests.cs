using System.Reflection;
using System.Reflection.Metadata;
using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a window mounts the affected Components again after .NET Hot Reload updates the code of an app.</summary>
/// <remarks>
/// <para>
/// A test cannot edit code, so a Component reads what it builds from a <see cref="Code"/> object, which the test changes
/// as a developer would change the code, before it reports the update with the types that hold that code. An update
/// concerns every window in the process, so these tests run alone.
/// </para>
/// </remarks>
[NotInParallel]
public sealed class HotReloadTests
{
    /// <summary>Checks that .NET can find the handler it calls after an update.</summary>
    [Test]
    public async Task The_core_declares_a_metadata_update_handler()
    {
        var handlers = typeof(HotReload).Assembly.GetCustomAttributes<MetadataUpdateHandlerAttribute>().Select(static attribute => attribute.HandlerType);
        var method = typeof(HotReload).GetMethod(nameof(HotReload.UpdateApplication), BindingFlags.Static | BindingFlags.Public, [typeof(Type[])]);

        await Assert.That(handlers).Contains(typeof(HotReload));
        await Assert.That(method).IsNotNull();
    }

    /// <summary>Checks that an updated Component is unmounted and mounted again with the same props, and that the window presents the result.</summary>
    [Test]
    public async Task An_updated_component_is_mounted_again_with_the_same_props_and_presented()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var code = new Code { Position = 1f };
        var card = headless.Window.Mount(Card.Build, code);
        headless.RenderFrames();

        code.Position = 5f;
        HotReload.UpdateApplication([typeof(Card)]);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("5");
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(code.Runs).IsEqualTo(2);
        await Assert.That(code.Cleanups).IsEqualTo(1);
        await Assert.That(card.IsRemoved).IsFalse();
    }

    /// <summary>Checks that a Signal kept outside the updated Component keeps its value, and still updates what is mounted again.</summary>
    [Test]
    public async Task State_in_signals_outside_the_updated_component_survives()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var position = new Signal<float>(1f);
        var code = new Code();
        headless.Window.Mount(Follower.Build, (code, position));
        position.Value = 9f;
        headless.RenderFrames();

        HotReload.UpdateApplication([typeof(Follower)]);
        headless.RenderFrames();
        var reloaded = Positions(gpu.LastFrame);
        position.Value = 12f;
        headless.RenderFrames();

        await Assert.That(reloaded).IsEqualTo("9");
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("12");
        await Assert.That(code.Runs).IsEqualTo(2);
    }

    /// <summary>Checks that an updated child is mounted again at its place, without running the Component around it, and that the handle its parent holds stays valid.</summary>
    [Test]
    public async Task A_nested_component_is_mounted_again_in_place_and_its_parent_does_not_run()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var shelf = new Code();
        var card = new Code { Position = 2f };
        headless.Window.Mount(Shelf.Build, (shelf, card));
        headless.RenderFrames();
        var child = shelf.Child;

        card.Position = 5f;
        HotReload.UpdateApplication([typeof(Card)]);
        headless.RenderFrames();
        var reloaded = Positions(gpu.LastFrame);
        child.Remove();
        headless.RenderFrames();

        await Assert.That(reloaded).IsEqualTo("0,1,5,3");
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("0,1,3");
        await Assert.That(shelf.Runs).IsEqualTo(1);
        await Assert.That(card.Runs).IsEqualTo(2);
        await Assert.That(card.Cleanups).IsEqualTo(2);
    }

    /// <summary>Checks that a Component inside an updated one is mounted once, by the Component around it.</summary>
    [Test]
    public async Task A_component_inside_an_updated_component_is_mounted_once()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var shelf = new Code();
        var card = new Code { Position = 2f };
        headless.Window.Mount(Shelf.Build, (shelf, card));

        HotReload.UpdateApplication([typeof(Shelf), typeof(Card)]);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("0,1,2,3");
        await Assert.That(shelf.Runs).IsEqualTo(2);
        await Assert.That(card.Runs).IsEqualTo(2);
        await Assert.That(card.Cleanups).IsEqualTo(1);
    }

    /// <summary>Checks that the children of a Signal Collection are mounted again at their places, and follow later edits.</summary>
    [Test]
    public async Task The_children_of_a_signal_collection_are_mounted_again_in_their_places()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var rows = new Code();
        var each = new SignalCollection<(Code, int)>([(rows, 1), (rows, 2), (rows, 3)]);
        headless.Window.MountEach(each, Row.Build);
        headless.RenderFrames();

        rows.Position = 10f;
        HotReload.UpdateApplication([typeof(Row)]);
        headless.RenderFrames();
        var reloaded = Positions(gpu.LastFrame);
        each.Move(2, 0);
        each.RemoveAt(1);
        each.Add((rows, 4));
        headless.RenderFrames();

        await Assert.That(reloaded).IsEqualTo("11,12,13");
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("13,12,14");
    }

    /// <summary>Checks that an update to a type that declares no Component, such as a helper, mounts every Component again, collections included.</summary>
    [Test]
    public async Task An_update_to_a_type_that_declares_no_component_mounts_every_component_again()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var card = new Code { Position = 1f };
        var rows = new Code();
        headless.Window.Mount(Card.Build, card);
        headless.Window.MountEach(new SignalCollection<(Code, int)>([(rows, 2), (rows, 3)]), Row.Build);

        card.Position = 7f;
        rows.Position = 10f;
        HotReload.UpdateApplication([typeof(Helper)]);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("7,12,13");
        await Assert.That(card.Runs).IsEqualTo(2);
        await Assert.That(rows.Runs).IsEqualTo(4);
        await Assert.That(rows.Cleanups).IsEqualTo(2);
    }

    /// <summary>Checks that an update that does not name its types mounts every Component again.</summary>
    [Test]
    public async Task An_update_of_unknown_types_mounts_every_component_again()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var card = new Code();
        headless.Window.Mount(Card.Build, card);

        HotReload.UpdateApplication(null);
        headless.RenderFrames();

        await Assert.That(card.Runs).IsEqualTo(2);
    }

    /// <summary>Checks that the lambdas of a type are updated with it.</summary>
    [Test]
    public async Task A_lambda_component_belongs_to_the_type_it_is_written_in()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var card = new Code();
        var other = new Code();
        headless.Window.Mount(Lambdas.Create(), card);
        headless.Window.Mount(Card.Build, other);

        HotReload.UpdateApplication([typeof(Lambdas)]);
        headless.RenderFrames();

        await Assert.That(card.Runs).IsEqualTo(2);
        await Assert.That(other.Runs).IsEqualTo(1);
    }

    /// <summary>Checks that reloading many times leaves no extra Elements, subscriptions or Bindings, with nested Components and a Signal Collection.</summary>
    [Test]
    public async Task Repeated_updates_leave_no_extra_elements_or_subscriptions()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var tally = new Tally();
        var items = new SignalCollection<Tally>([tally, tally]);
        var page = headless.Window.Mount(Page.Build, (tally, items));
        var probe = headless.Window.AddGroup();
        var firstFree = probe.Id.Index;
        probe.Remove();

        for (var i = 0; i < 25; i++)
        {
            HotReload.UpdateApplication([typeof(Page)]);
            headless.RenderFrames();
            HotReload.UpdateApplication([typeof(Leaf)]);
            headless.RenderFrames();
            HotReload.UpdateApplication(null);
            headless.RenderFrames();
        }

        tally.Calls = 0;
        tally.Source.Value = 1f;
        var calls = tally.Calls;
        items.Add(tally);
        headless.RenderFrames();
        var quads = gpu.LastFrame.Quads.Length;
        var next = headless.Window.AddGroup().Id.Index;
        page.Remove();
        tally.Calls = 0;
        tally.Source.Value = 2f;
        items.Add(tally);
        headless.RenderFrames();

        // The page, its leaf and the two rows each subscribe once and bind once.
        await Assert.That(calls).IsEqualTo(8);
        await Assert.That(quads).IsEqualTo(5);
        await Assert.That(next).IsLessThanOrEqualTo(firstFree + 2);
        await Assert.That(tally.Calls).IsEqualTo(0);
        await Assert.That(tally.Runs - tally.Cleanups).IsEqualTo(0);
        await Assert.That(gpu.LastFrame.Quads.Length).IsEqualTo(0);
    }

    /// <summary>Checks that a Component that throws after an update is reported and leaves the app running, and that the next update recovers it in its place, even one to other types.</summary>
    [Test]
    public async Task A_component_that_throws_after_an_update_is_reported_and_recovered_by_the_next_one()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        using var failures = new Failures();
        var shelf = new Code();
        var card = new Code { Position = 2f };
        headless.Window.Mount(Shelf.Build, (shelf, card));
        headless.Window.Mount(Row.Build, (new Code(), 40));
        headless.RenderFrames();
        var child = shelf.Child;

        card.IsBroken = true;
        HotReload.UpdateApplication([typeof(Card)]);
        headless.RenderFrames();
        var broken = Positions(gpu.LastFrame);
        var reported = failures.Messages;
        card.IsBroken = false;
        card.Position = 6f;
        HotReload.UpdateApplication([typeof(Row)]);
        headless.RenderFrames();
        var recovered = Positions(gpu.LastFrame);
        child.Remove();
        headless.RenderFrames();

        await Assert.That(broken).IsEqualTo("0,1,3,40");
        await Assert.That(reported).IsEqualTo("Build: broken");
        await Assert.That(recovered).IsEqualTo("0,1,6,3,40");
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("0,1,3,40");
        await Assert.That(failures.Messages).IsEqualTo("Build: broken");
        await Assert.That(card.Runs - card.Cleanups).IsEqualTo(0);
        await Assert.That(shelf.Runs).IsEqualTo(1);
    }

    /// <summary>Checks that a Component that keeps throwing is reported at each update and leaves nothing behind, and is forgotten once its Element is removed.</summary>
    [Test]
    public async Task A_component_that_keeps_throwing_leaves_nothing_behind_and_can_be_removed()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        using var failures = new Failures();
        var tally = new Tally();
        var leaf = headless.Window.Mount(Leaf.Build, tally);

        tally.IsBroken = true;
        for (var i = 0; i < 3; i++)
            HotReload.UpdateApplication([typeof(Leaf)]);

        headless.RenderFrames();
        HotReload.UpdateApplication([typeof(Leaf)]);
        headless.RenderFrames();
        tally.Calls = 0;
        tally.Source.Value = 1f;
        var calls = tally.Calls;
        leaf.Remove();
        HotReload.UpdateApplication(null);
        headless.RenderFrames();

        await Assert.That(failures.Messages).IsEqualTo("Build: broken,Build: broken");
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(tally.Runs).IsEqualTo(3);
        await Assert.That(gpu.LastFrame.Quads.Length).IsEqualTo(0);
    }

    /// <summary>Checks that a Component that returns a child Component's Element is mounted again with it, at the same place.</summary>
    [Test]
    public async Task A_component_that_returns_a_child_component_is_mounted_again_with_it()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var wrapper = new Code();
        var card = new Code { Position = 2f };
        var element = headless.Window.Mount(Wrapper.Build, (wrapper, card));
        headless.Window.AddBox(At(3f), Color.Black);

        card.Position = 5f;
        HotReload.UpdateApplication([typeof(Card)]);
        headless.RenderFrames();
        var reloaded = Positions(gpu.LastFrame);
        HotReload.UpdateApplication([typeof(Wrapper)]);
        headless.RenderFrames();
        element.Remove();
        headless.RenderFrames();

        await Assert.That(reloaded).IsEqualTo("5,3");
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("3");
        await Assert.That(wrapper.Runs).IsEqualTo(3);
        await Assert.That(card.Runs).IsEqualTo(3);
        await Assert.That(wrapper.Runs - wrapper.Cleanups).IsEqualTo(0);
        await Assert.That(card.Runs - card.Cleanups).IsEqualTo(0);
    }

    /// <summary>Checks that a Component that throws after the child Component it returns has mounted leaves nothing of either, and recovers.</summary>
    [Test]
    public async Task A_component_that_throws_after_its_child_mounted_leaves_nothing_of_either()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        using var failures = new Failures();
        var wrapper = new Code();
        var card = new Code { Position = 2f };
        var element = headless.Window.Mount(Wrapper.Build, (wrapper, card));
        headless.Window.AddBox(At(3f), Color.Black);

        wrapper.IsBroken = true;
        HotReload.UpdateApplication([typeof(Wrapper)]);
        headless.RenderFrames();
        var broken = Positions(gpu.LastFrame);
        var live = card.Runs - card.Cleanups;
        wrapper.IsBroken = false;
        HotReload.UpdateApplication([typeof(Wrapper)]);
        headless.RenderFrames();

        await Assert.That(broken).IsEqualTo("3");
        await Assert.That(live).IsEqualTo(0);
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("2,3");
        await Assert.That(element.IsRemoved).IsFalse();
    }

    /// <summary>Checks that a cleanup that throws during an update is reported, and that the Component is mounted again all the same.</summary>
    [Test]
    public async Task A_cleanup_that_throws_during_an_update_is_reported_and_the_component_is_mounted_again()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        using var failures = new Failures();
        var code = new Code { Position = 1f, IsCleanupBroken = true };
        headless.Window.Mount(Card.Build, code);

        code.Position = 4f;
        HotReload.UpdateApplication([typeof(Card)]);
        headless.RenderFrames();

        await Assert.That(failures.Messages).IsEqualTo("Build: broken cleanup");
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("4");
        code.IsCleanupBroken = false;
    }

    /// <summary>Checks that a Component mounted again reads the same Environment, including the values the Component around it provided.</summary>
    [Test]
    public async Task A_component_mounted_again_reads_the_same_environment()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var code = new Code();
        headless.Window.Mount(
            static (setup, code) =>
            {
                setup.Provide(new Offset(21f));
                var group = setup.AddGroup();
                group.Mount(Reader.Build, code);

                return group;
            },
            code);

        HotReload.UpdateApplication([typeof(Reader)]);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("21");
        await Assert.That(code.Runs).IsEqualTo(2);
    }

    /// <summary>Checks that an update reported on another thread, as .NET reports it, is applied at the next frame on the UI thread.</summary>
    [Test]
    public async Task An_update_from_another_thread_is_applied_at_the_next_frame()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var code = new Code { Position = 1f };
        headless.Window.Mount(Card.Build, code);
        headless.RenderFrames();

        code.Position = 8f;
        var reporter = new Thread(static () => HotReload.UpdateApplication([typeof(Card)]));
        reporter.Start();
        reporter.Join();
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("8");
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that an app can replace the Strategy that chooses the affected Components.</summary>
    [Test]
    public async Task A_strategy_the_app_sets_chooses_the_affected_components()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var code = new Code();
        headless.Window.Mount(Card.Build, code);

        HotReload.Strategy = new Nothing();
        try
        {
            HotReload.UpdateApplication(null);
            headless.RenderFrames();
        }
        finally
        {
            HotReload.Strategy = DeclaringTypeHotReloadStrategy.Default;
        }

        await Assert.That(code.Runs).IsEqualTo(1);
    }

    /// <summary>Checks that reloading repeatedly leaves only the Wake-ups of the Component mounted last.</summary>
    [Test]
    public async Task Reloading_repeatedly_leaves_no_extra_wake_ups()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        var code = new Tally();
        headless.Window.Mount(Alarm.Build, code);

        for (var i = 0; i < 3; i++)
        {
            HotReload.UpdateApplication([typeof(Alarm)]);
            headless.RenderFrames();
        }

        clock.Step(TimeSpan.FromMilliseconds(100));
        headless.RenderFrames();

        await Assert.That(code.Runs).IsEqualTo(4);
        await Assert.That(code.Calls).IsEqualTo(1);
    }

    /// <summary>Checks that a Component that throws after an update leaves no Wake-up behind, neither the old one nor its own.</summary>
    [Test]
    public async Task A_component_that_throws_after_an_update_leaves_no_wake_up()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        using var failures = new Failures();
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        var code = new Tally();
        headless.Window.Mount(Alarm.Build, code);

        code.IsBroken = true;
        HotReload.UpdateApplication([typeof(Alarm)]);
        headless.RenderFrames();
        clock.Step(TimeSpan.FromMilliseconds(100));
        headless.RenderFrames();

        await Assert.That(code.Runs).IsEqualTo(2);
        await Assert.That(code.Calls).IsEqualTo(0);
    }

    /// <summary>Helper: gets the rectangle of a Box at a horizontal position that tells it apart.</summary>
    /// <param name="x">The position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect At(float x) => new(x, 1f, 4f, 4f);

    /// <summary>Helper: lists the horizontal positions of the quads of a frame, in draw order.</summary>
    /// <param name="packet">The frame.</param>
    /// <returns>The positions, separated by commas.</returns>
    private static string Positions(FramePacket packet) => string.Join(',', packet.Quads.ToArray().Select(static quad => quad.Bounds.X));

    /// <summary>What a test changes in place of the code of a Component, and what the Component counts.</summary>
    private class Code
    {
        /// <summary>Gets or sets the horizontal position the Component draws at. The default is <c>0</c>.</summary>
        public float Position { get; set; }

        /// <summary>Gets or sets whether the Component throws once it has built its Elements. The default is <see langword="false"/>.</summary>
        public bool IsBroken { get; set; }

        /// <summary>Gets or sets whether the cleanup of the Component throws. The default is <see langword="false"/>.</summary>
        public bool IsCleanupBroken { get; set; }

        /// <summary>Gets or sets the number of times the Component ran. The default is <c>0</c>.</summary>
        public int Runs { get; set; }

        /// <summary>Gets or sets the number of times the cleanup of the Component ran. The default is <c>0</c>.</summary>
        public int Cleanups { get; set; }

        /// <summary>Gets or sets the child the Component mounted last.</summary>
        public Element Child { get; set; }

        /// <summary>Counts a run, and registers the cleanup that counts its end.</summary>
        /// <param name="setup">The setup.</param>
        public void Count(ComponentSetup setup)
        {
            Runs++;
            setup.OnCleanup(() =>
            {
                Cleanups++;
                if (IsCleanupBroken)
                    throw new NotSupportedException("broken cleanup");
            });
        }

        /// <summary>Throws while <see cref="IsBroken"/> is set.</summary>
        /// <exception cref="NotSupportedException"><see cref="IsBroken"/> is set.</exception>
        public void ThrowIfBroken()
        {
            if (IsBroken)
                throw new NotSupportedException("broken");
        }
    }

    /// <summary>A <see cref="Code"/> whose Components also subscribe to and bind a Signal, and count what reaches them.</summary>
    private sealed class Tally : Code
    {
        /// <summary>Gets the Signal the Components subscribe to and bind.</summary>
        public Signal<float> Source { get; } = new(0f);

        /// <summary>Gets or sets the number of values that reached a subscription or a Binding. The default is <c>0</c>.</summary>
        public int Calls { get; set; }

        /// <summary>Subscribes to and binds <see cref="Source"/> for a Component.</summary>
        /// <param name="element">The Element of the Component.</param>
        public void Follow(Element element)
        {
            Source.Subscribe(this, static (tally, _) => tally.Calls++);
            element.Bind(Source, this, static (tally, _) => tally.Calls++);
        }
    }

    /// <summary>Collects the failures reported while it is open.</summary>
    private sealed class Failures : IDisposable
    {
        /// <summary>The failures, in the order they were reported.</summary>
        private readonly List<HotReloadFailure> _reported = [];

        /// <summary>Creates a collector that has heard of no failure.</summary>
        public Failures() => HotReload.Failed += _reported.Add;

        /// <summary>Gets the method and message of each failure, separated by commas.</summary>
        public string Messages => string.Join(',', _reported.Select(static failure => $"{failure.Component?.Method.Name}: {failure.Exception.Message}"));

        /// <inheritdoc/>
        public void Dispose() => HotReload.Failed -= _reported.Add;
    }

    /// <summary>A Component that schedules a Wake-up which counts its run, and then throws while its code is broken.</summary>
    private static class Alarm
    {
        /// <summary>Builds the Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="code">What counts the runs.</param>
        /// <returns>The Box of the Component.</returns>
        public static Element Build(ComponentSetup setup, Tally code)
        {
            code.Count(setup);
            var box = setup.AddBox(At(1f), Color.Black);
            setup.Environment.Get<AnimationClock>().Schedule(TimeSpan.FromMilliseconds(100), code, static (code, _) => code.Calls++);
            code.ThrowIfBroken();

            return box;
        }
    }

    /// <summary>A type that declares no Component, as a type with helpers does.</summary>
    private static class Helper;

    /// <summary>A type that declares a Component which draws one Box.</summary>
    private static class Card
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="code">What it builds.</param>
        /// <returns>The Box.</returns>
        public static Element Build(ComponentSetup setup, Code code)
        {
            code.Count(setup);
            var box = setup.AddBox(At(code.Position), Color.Black);
            code.ThrowIfBroken();

            return box;
        }
    }

    /// <summary>A type that declares a Component which mounts a <see cref="Card"/> between two Boxes.</summary>
    private static class Shelf
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="props">What it builds, and what its card builds.</param>
        /// <returns>The Box that holds the others.</returns>
        public static Element Build(ComponentSetup setup, (Code Own, Code Card) props)
        {
            props.Own.Count(setup);
            var box = setup.AddBox(At(0f), Color.Black);
            box.AddBox(At(1f), Color.Black);
            props.Own.Child = box.Mount(Card.Build, props.Card);
            box.AddBox(At(3f), Color.Black);

            return box;
        }
    }

    /// <summary>A type that declares a Component which returns the Element of a <see cref="Card"/>.</summary>
    private static class Wrapper
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="props">What it builds, and what its card builds.</param>
        /// <returns>The Element of the card.</returns>
        public static Element Build(ComponentSetup setup, (Code Own, Code Card) props)
        {
            props.Own.Count(setup);
            var card = setup.Mount(Card.Build, props.Card);
            props.Own.ThrowIfBroken();

            return card;
        }
    }

    /// <summary>A type that declares the Component of one item.</summary>
    private static class Row
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="props">What it builds, and the item.</param>
        /// <returns>The Box.</returns>
        public static Element Build(ComponentSetup setup, (Code Code, int Item) props)
        {
            props.Code.Count(setup);

            return setup.AddBox(At(props.Code.Position + props.Item), Color.Black);
        }
    }

    /// <summary>A type that declares a Component written as a lambda.</summary>
    private static class Lambdas
    {
        /// <summary>Creates the Component.</summary>
        /// <returns>A lambda that captures, so the compiler puts it in a type of its own.</returns>
        public static Component<Code> Create()
        {
            var color = Color.Black;

            return (setup, code) =>
            {
                code.Count(setup);

                return setup.AddBox(At(code.Position), color);
            };
        }
    }

    /// <summary>A type that declares a Component which draws where a Signal says.</summary>
    private static class Follower
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="props">What counts, and the horizontal position.</param>
        /// <returns>The Box.</returns>
        public static Element Build(ComponentSetup setup, (Code Code, Signal<float> Position) props)
        {
            props.Code.Count(setup);
            var box = setup.AddBox(At(0f), Color.Black);
            ((Element)box).Bind(props.Position, box, static (box, x) => box.Bounds = At(x));

            return box;
        }
    }

    /// <summary>A type that declares a Component with a child Component and a child for each item of a Signal Collection.</summary>
    private static class Page
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="props">What counts, and the items.</param>
        /// <returns>The Box.</returns>
        public static Element Build(ComponentSetup setup, (Tally Tally, SignalCollection<Tally> Items) props)
        {
            props.Tally.Count(setup);
            var box = setup.AddBox(At(0f), Color.Black);
            props.Tally.Follow(box);
            box.Mount(Leaf.Build, props.Tally);
            box.MountEach(props.Items, Leaf.Build);

            return box;
        }
    }

    /// <summary>A type that declares a Component which follows a Signal.</summary>
    private static class Leaf
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="tally">What counts.</param>
        /// <returns>The Box.</returns>
        public static Element Build(ComponentSetup setup, Tally tally)
        {
            tally.Count(setup);
            var box = setup.AddBox(At(1f), Color.Black);
            tally.ThrowIfBroken();
            tally.Follow(box);

            return box;
        }
    }

    /// <summary>A value a Component provides to its subtree.</summary>
    /// <param name="X">The horizontal position.</param>
    private sealed record Offset(float X);

    /// <summary>A type that declares a Component which draws where the Environment says.</summary>
    private static class Reader
    {
        /// <summary>The Component.</summary>
        /// <param name="setup">The setup.</param>
        /// <param name="code">What counts.</param>
        /// <returns>The Box.</returns>
        public static Element Build(ComponentSetup setup, Code code)
        {
            code.Count(setup);

            return setup.AddBox(At(setup.Environment.Get<Offset>().X), Color.Black);
        }
    }

    /// <summary>A Strategy that finds no Component affected.</summary>
    private sealed class Nothing : IHotReloadStrategy
    {
        /// <inheritdoc/>
        public Predicate<Delegate> SelectAffected(IReadOnlyList<Type>? updatedTypes, IReadOnlySet<Type> componentTypes) => static _ => false;
    }
}
