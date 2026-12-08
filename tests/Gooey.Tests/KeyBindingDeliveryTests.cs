using Gooey;
using Gooey.Commands;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that key presses invoke the Commands of Key Bindings: their order against Interceptors and Behaviors, scopes, chords, text input and failures.</summary>
public sealed class KeyBindingDeliveryTests
{
    /// <summary>Checks that a key press that matches a binding runs the Command with the arguments of the binding, once.</summary>
    [Test]
    public async Task Pressing_a_bound_key_invokes_the_command_with_the_arguments_of_the_binding()
    {
        using var scene = Open(out _, out _, out var log, """[{ "key": "Ctrl+1", "command": "keys.select", "args": { "Index": 3 } }]""");

        scene.PressKey(Key.D1, KeyModifiers.Ctrl);

        await Assert.That(string.Join(',', log)).IsEqualTo("select 3");
    }

    /// <summary>Checks that a key that no binding names invokes nothing and is not handled.</summary>
    [Test]
    public async Task A_key_without_a_binding_invokes_nothing()
    {
        using var scene = Open(out _, out _, out var log, """[{ "key": "Ctrl+1", "command": "keys.select" }]""");
        var seen = 0;
        scene.Window.Root.AddBehavior(new Counts(() => seen++));

        scene.PressKey(Key.D2, KeyModifiers.Ctrl);

        await Assert.That(log).IsEmpty();
        await Assert.That(seen).IsEqualTo(1);
    }

    /// <summary>Checks that a binding is looked up after the Interceptors, so an Interceptor that handles the key stops the shortcut.</summary>
    [Test]
    public async Task An_interceptor_that_handles_the_key_stops_the_shortcut()
    {
        using var scene = Open(out _, out _, out var log, """[{ "key": "Ctrl+S", "command": "keys.save" }]""");
        scene.Window.Root.Intercept<KeyInput>(static (in KeyInput key, ref InputContext context) =>
        {
            if (key.Kind == KeyEventKind.Down && key.Key == Key.S)
                context.Handle();
        });

        scene.PressKey(Key.S, KeyModifiers.Ctrl);

        await Assert.That(log).IsEmpty();
    }

    /// <summary>Checks that a binding that applies everywhere runs after the Behaviors, so a Behavior that handles the key keeps priority.</summary>
    [Test]
    public async Task A_behavior_that_handles_the_key_keeps_priority_over_a_global_binding()
    {
        using var scene = Open(out _, out var child, out var log, """[{ "key": "Ctrl+S", "command": "keys.save" }]""");
        child.IsFocusable = true;
        child.Focus();
        var behavior = child.AddBehavior(new Takes(Key.S));

        scene.PressKey(Key.S, KeyModifiers.Ctrl);
        behavior.Enabled = false;
        scene.PressKey(Key.S, KeyModifiers.Ctrl);

        await Assert.That(behavior.Taken).IsEqualTo(1);
        await Assert.That(string.Join(',', log)).IsEqualTo("save");
    }

    /// <summary>Checks that a binding in a scope of the focused Element's path wins over a global binding and runs before its Behaviors.</summary>
    [Test]
    public async Task A_scoped_binding_wins_over_a_global_one_and_runs_before_the_behaviors()
    {
        using var scene = Open(out var parent, out var child, out var log, """
            [
              { "key": "Enter", "command": "keys.save" },
              { "key": "Enter", "command": "keys.send", "scope": "composer" }
            ]
            """);
        parent.AddBehavior(new KeyScopeBehavior("composer"));
        child.IsFocusable = true;
        child.Focus();
        var behavior = child.AddBehavior(new Takes(Key.Enter));

        scene.PressKey(Key.Enter);

        await Assert.That(string.Join(',', log)).IsEqualTo("send");
        await Assert.That(behavior.Taken).IsEqualTo(0);
    }

    /// <summary>Checks that a scoped binding does not apply outside its scope, where the global binding does.</summary>
    [Test]
    public async Task A_scoped_binding_does_not_apply_outside_its_scope()
    {
        using var scene = Open(out var parent, out var child, out var log, """
            [
              { "key": "Enter", "command": "keys.save" },
              { "key": "Enter", "command": "keys.send", "scope": "composer" }
            ]
            """);
        parent.AddBehavior(new KeyScopeBehavior("composer"));
        child.IsFocusable = true;

        scene.PressKey(Key.Enter);
        child.Focus();
        scene.PressKey(Key.Enter);
        scene.Window.ClearFocus();
        scene.PressKey(Key.Enter);

        await Assert.That(string.Join(',', log)).IsEqualTo("save,send,save");
    }

    /// <summary>Checks that the innermost scope on the path wins.</summary>
    [Test]
    public async Task The_innermost_scope_on_the_path_wins()
    {
        using var scene = Open(out var parent, out var child, out var log, """
            [
              { "key": "F2", "command": "keys.save", "scope": "outer" },
              { "key": "F2", "command": "keys.send", "scope": "inner" }
            ]
            """);
        parent.AddBehavior(new KeyScopeBehavior("outer"));
        child.AddBehavior(new KeyScopeBehavior("inner"));
        child.IsFocusable = true;
        child.Focus();

        scene.PressKey(Key.F2);

        await Assert.That(string.Join(',', log)).IsEqualTo("send");
    }

    /// <summary>Checks that a chord waits for its next stroke, shows that it is pending, and runs the Command when it completes.</summary>
    [Test]
    public async Task A_chord_waits_for_the_next_stroke_and_runs_when_it_completes()
    {
        using var scene = Open(out _, out _, out var log, """[{ "key": "Ctrl+K Ctrl+S", "command": "keys.save" }]""");
        var changes = 0;
        scene.Window.PendingChordChanged += _ => changes++;

        scene.PressKey(Key.K, KeyModifiers.Ctrl);
        var pending = scene.Window.PendingChord;
        var logAfterFirst = log.Count;
        scene.PressKey(Key.S, KeyModifiers.Ctrl);

        await Assert.That(pending?.ToString()).IsEqualTo("Ctrl+K");
        await Assert.That(logAfterFirst).IsEqualTo(0);
        await Assert.That(string.Join(',', log)).IsEqualTo("save");
        await Assert.That(scene.Window.PendingChord).IsNull();
        await Assert.That(changes).IsEqualTo(2);
    }

    /// <summary>Checks that a key that does not continue a chord cancels it, and that the key is not delivered.</summary>
    [Test]
    public async Task A_key_that_does_not_continue_a_chord_cancels_it()
    {
        using var scene = Open(out _, out _, out var log, """
            [
              { "key": "Ctrl+K Ctrl+S", "command": "keys.save" },
              { "key": "X", "command": "keys.send" }
            ]
            """);
        var seen = 0;
        scene.Window.Root.AddBehavior(new Counts(() => seen++));

        scene.PressKey(Key.K, KeyModifiers.Ctrl);
        scene.PressKey(Key.X);
        var seenAfterCancel = seen;
        scene.PressKey(Key.X);

        await Assert.That(seenAfterCancel).IsEqualTo(1);
        await Assert.That(string.Join(',', log)).IsEqualTo("send");
        await Assert.That(scene.Window.PendingChord).IsNull();
    }

    /// <summary>Checks that a chord is dropped when the time limit passes.</summary>
    [Test]
    public async Task A_chord_is_dropped_when_the_time_limit_passes()
    {
        using var scene = Open(out _, out _, out var log, """[{ "key": "Ctrl+K Ctrl+S", "command": "keys.save" }]""");
        var clock = scene.Window.AnimationClock;
        clock.Pause();
        scene.Window.KeyChordTimeout = TimeSpan.FromMilliseconds(500);

        scene.PressKey(Key.K, KeyModifiers.Ctrl);
        clock.Step(TimeSpan.FromMilliseconds(499));
        var before = scene.Window.PendingChord?.ToString();
        clock.Step(TimeSpan.FromMilliseconds(1));
        var after = scene.Window.PendingChord;
        scene.PressKey(Key.S, KeyModifiers.Ctrl);

        await Assert.That(before).IsEqualTo("Ctrl+K");
        await Assert.That(after).IsNull();
        await Assert.That(log).IsEmpty();
    }

    /// <summary>Checks that a chord that timed out with no key after it tells the subscribers when the frame runs.</summary>
    [Test]
    public async Task A_timed_out_chord_tells_the_subscribers_at_the_next_frame()
    {
        using var scene = Open(out _, out _, out _, """[{ "key": "Ctrl+K Ctrl+S", "command": "keys.save" }]""");
        var clock = scene.Window.AnimationClock;
        clock.Pause();
        var changes = 0;
        scene.Window.PendingChordChanged += _ => changes++;

        scene.PressKey(Key.K, KeyModifiers.Ctrl);
        clock.Step(TimeSpan.FromSeconds(2));
        scene.RenderFrames();

        await Assert.That(changes).IsEqualTo(2);
    }

    /// <summary>Checks that typing keys are left to an Element that takes text, unless the binding allows them, while shortcuts still run.</summary>
    [Test]
    public async Task Typing_keys_are_left_to_an_element_that_takes_text_unless_the_binding_allows_them()
    {
        using var scene = Open(out var parent, out _, out var log, """
            [
              { "key": "A", "command": "keys.save" },
              { "key": "Enter", "command": "keys.send", "allowInTextInput": true },
              { "key": "Ctrl+S", "command": "keys.save" }
            ]
            """);
        parent.AddBehavior(new TextInputBehavior());
        parent.IsFocusable = true;
        parent.Focus();

        scene.PressKey(Key.A);
        scene.PressKey(Key.Enter);
        scene.PressKey(Key.S, KeyModifiers.Ctrl);
        parent.Blur();
        scene.PressKey(Key.A);

        await Assert.That(string.Join(',', log)).IsEqualTo("send,save,save");
    }

    /// <summary>Checks that the character a taken key types is not delivered to Behaviors.</summary>
    [Test]
    public async Task The_character_of_a_key_that_a_binding_took_is_not_delivered()
    {
        using var scene = Open(out _, out _, out var log, """[{ "key": "Slash", "command": "keys.save" }]""");
        var characters = 0;
        scene.Window.Root.AddBehavior(new Counts(() => characters++, KeyEventKind.Character));

        scene.SendKey(Key.Slash);
        scene.SendText("/");
        scene.SendKey(Key.Slash, KeyEventKind.Up);
        scene.SendText("x");

        await Assert.That(string.Join(',', log)).IsEqualTo("save");
        await Assert.That(characters).IsEqualTo(1);
    }

    /// <summary>Checks that a Command that is not registered in the window is reported, not thrown.</summary>
    [Test]
    public async Task An_unknown_command_is_reported_and_not_thrown()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var elsewhere = new CommandRegistry();
        elsewhere.Register<SaveKeys>(static _ => { });
        scene.Window.KeyBindings = KeyBindingSet.Load("""[{ "key": "Ctrl+S", "command": "keys.save" }]""", elsewhere);
        CommandFailure? failure = null;
        scene.Window.CommandFailed += (Window _, in CommandFailure reported) => failure = reported;

        scene.PressKey(Key.S, KeyModifiers.Ctrl);

        await Assert.That(failure?.Kind).IsEqualTo(CommandFailureKind.UnknownCommand);
        await Assert.That(failure?.Binding.Command).IsEqualTo("keys.save");
    }

    /// <summary>Checks that a handler that throws, and arguments that do not fit, are reported and input handling goes on.</summary>
    [Test]
    public async Task A_failing_command_is_reported_and_input_handling_goes_on()
    {
        using var scene = Open(out _, out _, out var log, """
            [
              { "key": "F1", "command": "keys.select", "args": { "Index": "not a number" } },
              { "key": "F2", "command": "keys.fail" },
              { "key": "F3", "command": "keys.save" }
            ]
            """);
        var failures = new List<CommandFailure>();
        scene.Window.CommandFailed += (Window _, in CommandFailure reported) => failures.Add(reported);

        scene.PressKey(Key.F1);
        scene.PressKey(Key.F2);
        scene.PressKey(Key.F3);

        await Assert.That(failures.Count(static failure => failure.Kind == CommandFailureKind.Failed)).IsEqualTo(2);
        await Assert.That(failures[1].Exception?.Message).IsEqualTo("broken");
        await Assert.That(string.Join(',', log)).IsEqualTo("save");
    }

    /// <summary>Checks that resolving key presses allocates nothing, for keys with no binding, and for a chord that starts and is cancelled.</summary>
    [Test]
    public async Task Resolving_key_presses_allocates_nothing()
    {
        using var scene = Open(out var parent, out var child, out _, """
            [
              { "key": "Ctrl+K Ctrl+S", "command": "keys.save" },
              { "key": "Enter", "command": "keys.send", "scope": "composer" }
            ]
            """);
        parent.AddBehavior(new KeyScopeBehavior("composer"));
        child.IsFocusable = true;
        child.Focus();
        for (var i = 0; i < 100; i++)
            Press(scene);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
            Press(scene);

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);

        static void Press(FakeFontScene scene)
        {
            scene.PressKey(Key.A);
            scene.PressKey(Key.K, KeyModifiers.Ctrl);
            scene.PressKey(Key.X);
        }
    }

    /// <summary>Opens a window with two nested Boxes and Key Bindings loaded from JSON, over Commands that write to a log.</summary>
    /// <param name="parent">The outer Box.</param>
    /// <param name="child">The inner Box.</param>
    /// <param name="log">What the Commands wrote.</param>
    /// <param name="json">The Key Bindings.</param>
    private static FakeFontScene Open(out Box parent, out Box child, out List<string> log, string json)
    {
        var scene = new FakeFontScene(new RecordingGpuBackend());
        parent = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        child = parent.AddBox(new Rect(10f, 10f, 20f, 20f), Color.White);
        scene.RenderFrames();

        var entries = new List<string>();
        log = entries;
        var registry = scene.Window.Environment.Get<CommandRegistry>();
        registry.Register<SaveKeys>(_ => entries.Add("save"));
        registry.Register<SendKeys>(_ => entries.Add("send"));
        registry.Register<SelectKeys>(command => entries.Add($"select {command.Index}"));
        registry.Register<FailKeys>(static _ => throw new InvalidOperationException("broken"));
        scene.Window.KeyBindings = KeyBindingSet.Load(json, registry);

        return scene;
    }

    /// <summary>A Behavior that counts the reports of one kind that it sees.</summary>
    /// <param name="count">What to run for each report.</param>
    /// <param name="kind">The kind of report to count.</param>
    private sealed class Counts(Action count, KeyEventKind kind = KeyEventKind.Down) : KeyBehavior
    {
        /// <inheritdoc/>
        protected override void OnKey(in KeyInput key, ref InputContext context)
        {
            if (key.Kind == kind)
                count();
        }
    }

    /// <summary>A Behavior that handles the down report of a key while it is enabled.</summary>
    /// <param name="key">The key.</param>
    private sealed class Takes(Key key) : KeyBehavior
    {
        /// <summary>Gets or sets whether the Behavior handles the key. The default is <see langword="true"/>.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets the number of key presses it handled.</summary>
        public int Taken { get; private set; }

        /// <inheritdoc/>
        protected override void OnKey(in KeyInput input, ref InputContext context)
        {
            if (!Enabled || input.Kind != KeyEventKind.Down || input.Key != key)
                return;

            Taken++;
            context.Handle();
        }
    }
}

/// <summary>Saves the keys.</summary>
[Command("keys.save", Risk = CommandRisk.Safe)]
public sealed partial record SaveKeys;

/// <summary>Sends the keys.</summary>
[Command("keys.send", Risk = CommandRisk.Safe)]
public sealed partial record SendKeys;

/// <summary>Selects an item of the keys.</summary>
/// <param name="Index">The position of the item.</param>
[Command("keys.select", Risk = CommandRisk.Safe)]
public sealed partial record SelectKeys(int Index = 0);

/// <summary>Fails when it runs.</summary>
[Command("keys.fail", Risk = CommandRisk.Safe)]
public sealed partial record FailKeys;
