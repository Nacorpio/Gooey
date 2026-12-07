using Gooey;
using Gooey.Commands;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that Components read values from the Environment by their type, and that a subtree can provide its own.</summary>
public sealed class EnvironmentTests
{
    /// <summary>A color that stands for the value the app provides.</summary>
    private static readonly Color _red = new(1f, 0f, 0f);

    /// <summary>A color that stands for the value a subtree provides.</summary>
    private static readonly Color _green = new(0f, 1f, 0f);

    /// <summary>A color that stands for the value a subtree provides inside another.</summary>
    private static readonly Color _blue = new(0f, 0f, 1f);

    /// <summary>Checks that a Component reads a value the app provided when it created the window.</summary>
    [Test]
    public async Task A_component_reads_a_value_the_app_provided_when_it_created_the_window()
    {
        var gpu = new RecordingGpuBackend();
        var environment = EnvironmentValues.Empty.With<IPalette>(new Palette(_red));
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48), environment);

        headless.Window.Mount(Swatch, 1f);
        headless.RenderFrames();

        await Assert.That(Fills(gpu.LastFrame)).IsEqualTo(Names(_red));
    }

    /// <summary>Checks that a service a Component replaces changes what its subtree draws, the nearest provider winning, and nothing beside it.</summary>
    [Test]
    public async Task A_service_replaced_for_one_subtree_changes_only_what_that_subtree_draws()
    {
        var gpu = new RecordingGpuBackend();
        var environment = EnvironmentValues.Empty.With<IPalette>(new Palette(_red));
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48), environment);
        var root = headless.Window.AddBox(At(0f), Color.Black);

        root.Mount(Swatch, 1f);
        root.Mount(Repainted, new RepaintedProps(2f, _green, static parent =>
        {
            parent.Mount(Swatch, 3f);
            parent.Mount(Repainted, new RepaintedProps(4f, _blue, static inner => inner.Mount(Swatch, 5f)));
            parent.Mount(Swatch, 6f);
        }));
        root.Mount(Swatch, 7f);
        headless.RenderFrames();

        await Assert.That(Fills(gpu.LastFrame)).IsEqualTo(Names(Color.Black, _red, _green, _green, _blue, _blue, _green, _red));
    }

    /// <summary>Checks that a Component mounted into a subtree after its Components have run reads what the subtree provides.</summary>
    [Test]
    public async Task A_component_mounted_into_a_subtree_later_reads_what_the_subtree_provides()
    {
        var gpu = new RecordingGpuBackend();
        var environment = EnvironmentValues.Empty.With<IPalette>(new Palette(_red));
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48), environment);
        Element inside = default;
        headless.Window.Mount(Repainted, new RepaintedProps(1f, _green, parent => inside = parent.AddBox(At(2f), Color.Black)));

        inside.Mount(Swatch, 3f);
        headless.RenderFrames();

        await Assert.That(Fills(gpu.LastFrame)).IsEqualTo(Names(_green, Color.Black, _green));
    }

    /// <summary>Checks that the values of a Component that returns a child Component reach that child and its subtree.</summary>
    [Test]
    public async Task A_component_that_returns_a_child_component_provides_its_values_to_it()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        var element = headless.Window.Mount(
            static (setup, color) =>
            {
                setup.Provide<IPalette>(new Palette(color));

                return setup.Mount(Swatch, 1f);
            },
            _green);
        element.Mount(Swatch, 2f);
        headless.RenderFrames();

        await Assert.That(Fills(gpu.LastFrame)).IsEqualTo(Names(_green, _green));
    }

    /// <summary>Checks that an Element that reuses the storage of a removed subtree does not read what that subtree provided.</summary>
    [Test]
    public async Task An_element_that_reuses_storage_does_not_read_what_the_removed_subtree_provided()
    {
        var gpu = new RecordingGpuBackend();
        var environment = EnvironmentValues.Empty.With<IPalette>(new Palette(_red));
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48), environment);
        var provider = headless.Window.Mount(Repainted, new RepaintedProps(1f, _green, static _ => { }));
        provider.Remove();

        var reused = headless.Window.AddBox(At(2f), Color.Black);
        reused.Mount(Swatch, 3f);
        headless.RenderFrames();

        await Assert.That(Fills(gpu.LastFrame)).IsEqualTo(Names(Color.Black, _red));
    }

    /// <summary>Checks that the window provides a Command registry, its Frame Queue and itself.</summary>
    [Test]
    public async Task The_window_provides_its_command_registry_frame_queue_and_itself()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        EnvironmentValues? read = null;

        headless.Window.Mount(
            (setup, _) =>
            {
                read = setup.Environment;

                return setup.AddBox(At(1f), Color.Black);
            },
            0);

        await Assert.That(read!.Get<CommandRegistry>()).IsSameReferenceAs(headless.Window.Environment.Get<CommandRegistry>());
        await Assert.That(read.Get<FrameQueue>()).IsSameReferenceAs(headless.Window.FrameQueue);
        await Assert.That(read.Get<Window>()).IsSameReferenceAs(headless.Window);
    }

    /// <summary>Checks that each window has a Command registry of its own, unless the app provides one to share.</summary>
    [Test]
    public async Task A_command_registry_the_app_provides_replaces_the_windows_own()
    {
        var shared = new CommandRegistry();
        using var sharing = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48), EnvironmentValues.Empty.With(shared));
        using var first = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        using var second = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));

        await Assert.That(sharing.Window.Environment.Get<CommandRegistry>()).IsSameReferenceAs(shared);
        await Assert.That(first.Window.Environment.Get<CommandRegistry>()).IsNotSameReferenceAs(second.Window.Environment.Get<CommandRegistry>());
    }

    /// <summary>Checks that reading a value nothing provides fails with an error that names its type.</summary>
    [Test]
    public async Task Reading_a_value_nothing_provides_fails_with_an_error_that_names_the_type()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));

        await Assert
            .That(() => headless.Window.Mount(Swatch, 1f))
            .Throws<InvalidOperationException>()
            .WithMessageContaining(typeof(IPalette).ToString());
    }

    /// <summary>Checks that a Component can ask for a value that may not be there without failing.</summary>
    [Test]
    public async Task A_component_can_ask_for_a_value_without_failing()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        static Element Optional(ComponentSetup setup, float x) =>
            setup.AddBox(At(x), setup.Environment.TryGet<IPalette>(out var palette) ? palette.Accent : Color.Black);

        headless.Window.Mount(Optional, 1f);
        headless.Window.Mount(Repainted, new RepaintedProps(2f, _green, static parent => parent.Mount(Optional, 3f)));
        headless.RenderFrames();

        await Assert.That(Fills(gpu.LastFrame)).IsEqualTo(Names(Color.Black, _green, _green));
    }

    /// <summary>Checks that a value is read by the type it was provided as, and by no other.</summary>
    [Test]
    public async Task A_value_is_read_by_the_type_it_was_provided_as()
    {
        var palette = new Palette(_red);

        var values = EnvironmentValues.Empty.With<IPalette>(palette).With(7);

        await Assert.That(values.Get<IPalette>()).IsSameReferenceAs(palette);
        await Assert.That(values.Get<int>()).IsEqualTo(7);
        await Assert.That(values.TryGet<Palette>(out _)).IsFalse();
        await Assert.That(values.TryGet<long>(out _)).IsFalse();
    }

    /// <summary>Checks that adding a value makes a new set and leaves the old one as it was.</summary>
    [Test]
    public async Task Adding_a_value_leaves_the_earlier_set_unchanged()
    {
        var first = EnvironmentValues.Empty.With(1);

        var second = first.With(2);

        await Assert.That(first.Get<int>()).IsEqualTo(1);
        await Assert.That(second.Get<int>()).IsEqualTo(2);
        await Assert.That(EnvironmentValues.Empty.TryGet<int>(out _)).IsFalse();
        await Assert.That(() => first.With<string>(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks that a Component can provide values only before it adds its Element, and only while it runs.</summary>
    [Test]
    public async Task A_component_provides_values_only_before_it_adds_its_element()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        ComponentSetup? kept = null;

        await Assert
            .That(() => headless.Window.Mount(
                static (setup, _) =>
                {
                    var box = setup.AddBox(At(1f), Color.Black);
                    setup.Provide(1);

                    return box;
                },
                0))
            .Throws<InvalidOperationException>();
        headless.Window.Mount(
            (setup, _) =>
            {
                kept = setup;

                return setup.AddBox(At(2f), Color.Black);
            },
            0);

        await Assert.That(() => kept!.Provide(2)).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that writing a Signal from the Environment updates only the Elements that read it, without running a Component again.</summary>
    [Test]
    public async Task Writing_a_signal_from_the_environment_updates_only_the_elements_that_read_it()
    {
        var gpu = new RecordingGpuBackend();
        var shared = new Signal<Color>(_red);
        var local = new Signal<Color>(_green);
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48), EnvironmentValues.Empty.With(shared));
        var runs = 0;
        Element Themed(ComponentSetup setup, float x)
        {
            runs++;
            var color = setup.Environment.Get<Signal<Color>>();
            var box = setup.AddBox(At(x), color.Value);
            color.Subscribe(new Painter(box), static (painter, value) => painter.Paint(value));

            return box;
        }

        headless.Window.Mount(Themed, 1f);
        headless.Window.Mount(
            (setup, _) =>
            {
                setup.Provide(local);

                return setup.Mount(Themed, 2f);
            },
            0);
        headless.RenderFrames();
        using var causes = InvalidationCauseLog.Start(capacity: 8);

        local.Value = _blue;
        headless.RenderFrames();

        await Assert.That(Fills(gpu.LastFrame)).IsEqualTo(Names(_red, _blue));
        await Assert.That(string.Join(',', causes.ToArray().Where(static cause => cause.Reason == InvalidationReason.SignalWrite).Select(static cause => cause.SignalId))).IsEqualTo($"{local.Id}");
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(runs).IsEqualTo(2);
    }

    /// <summary>Checks that reading from the Environment of a mounted Component allocates nothing, whether the value is there or not.</summary>
    [Test]
    public async Task Reading_after_a_component_is_mounted_allocates_nothing()
    {
        var environment = EnvironmentValues.Empty.With<IPalette>(new Palette(_red)).With(7);
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48), environment);
        EnvironmentValues? kept = null;
        headless.Window.Mount(
            (setup, _) =>
            {
                setup.Provide(_green);
                kept = setup.Environment;

                return setup.AddBox(At(1f), Color.Black);
            },
            0);
        Read(kept!, 1);

        // The minimum of several rounds ignores the one-off allocations of the runtime on a busy machine.
        var found = 0;
        var allocated = long.MaxValue;
        for (var round = 0; round < 5; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            found = Read(kept!, 10_000);
            allocated = Math.Min(allocated, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        await Assert.That(found).IsEqualTo(40_000);
        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Helper: a Component that draws a Box in the color of the <see cref="IPalette"/> it reads.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="x">The horizontal position.</param>
    /// <returns>The Box.</returns>
    private static Element Swatch(ComponentSetup setup, float x) => setup.AddBox(At(x), setup.Environment.Get<IPalette>().Accent);

    /// <summary>Helper: a Component that provides another palette to its subtree, and draws its own Box with it.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The props.</param>
    /// <returns>The root Box.</returns>
    private static Element Repainted(ComponentSetup setup, RepaintedProps props)
    {
        setup.Provide<IPalette>(new Palette(props.Accent));
        var box = setup.AddBox(At(props.X), setup.Environment.Get<IPalette>().Accent);
        props.Children(box);

        return box;
    }

    /// <summary>Helper: reads references, value types and a missing value from an Environment over and over.</summary>
    /// <param name="environment">The Environment.</param>
    /// <param name="times">The number of times.</param>
    /// <returns>The number of reads that found what they should, four each time.</returns>
    private static int Read(EnvironmentValues environment, int times)
    {
        var found = 0;
        for (var i = 0; i < times; i++)
        {
            if (environment.Get<IPalette>().Accent == _red)
                found++;
            if (environment.Get<int>() == 7)
                found++;
            if (environment.Get<Color>() == _green)
                found++;
            if (!environment.TryGet<string>(out _))
                found++;
        }

        return found;
    }

    /// <summary>Helper: gets a one-pixel rectangle that a test recognizes by its horizontal position.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect At(float x) => new(x, 0f, 1f, 1f);

    /// <summary>Helper: lists the fills of a frame's quads, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The colors, as one line.</returns>
    private static string Fills(FramePacket frame) => Names(frame.Quads.ToArray().Select(static quad => quad.Color).ToArray());

    /// <summary>Helper: writes colors as one line, which a failed assertion shows.</summary>
    /// <param name="colors">The colors.</param>
    /// <returns>The line.</returns>
    private static string Names(params Color[] colors) => string.Join(' ', colors.Select(static color => $"({color.R},{color.G},{color.B})"));

    /// <summary>Helper: an app service.</summary>
    private interface IPalette
    {
        /// <summary>Gets the accent color.</summary>
        public Color Accent { get; }
    }

    /// <summary>Helper: a palette with one color.</summary>
    /// <param name="Accent">The accent color.</param>
    private sealed record Palette(Color Accent) : IPalette;

    /// <summary>Helper: the props of <see cref="Repainted"/>.</summary>
    /// <param name="X">The position.</param>
    /// <param name="Accent">The color to provide.</param>
    /// <param name="Children">Adds the children to the root.</param>
    private sealed record RepaintedProps(float X, Color Accent, Action<Element> Children);

    /// <summary>Helper: the target of a subscription that recolors a Box.</summary>
    /// <param name="box">The Box.</param>
    private sealed class Painter(Box box)
    {
        /// <summary>Changes the fill of the Box.</summary>
        /// <param name="color">The color.</param>
        public void Paint(Color color) => box.Fill = color;
    }
}
