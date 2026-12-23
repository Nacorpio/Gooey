using Gooey.Commands;

/// <summary>Tests loading Key Bindings from data and resolving key chords to Commands.</summary>
public sealed class KeyBindingSetTests
{
    /// <summary>Checks that a binding loaded from JSON resolves its chord to its Command name.</summary>
    [Test]
    public async Task A_loaded_binding_resolves_its_chord_to_its_command()
    {
        var json = """[{ "key": "Ctrl+Shift+R", "command": "item.rename" }]""";

        var set = KeyBindingSet.Load(json, Registry());
        var found = set.TryResolve(KeyChord.Parse("Ctrl+Shift+R"), null, out var binding);

        await Assert.That(found).IsTrue();
        await Assert.That(binding!.Command).IsEqualTo("item.rename");
        await Assert.That(set.Problems.Count).IsEqualTo(0);
    }

    /// <summary>Checks that a multi-key chord with arguments resolves, and that the arguments invoke the Command.</summary>
    [Test]
    public async Task A_multi_key_chord_with_arguments_invokes_its_command_with_those_arguments()
    {
        var registry = new CommandRegistry();
        RenameItem? received = null;
        registry.Register<RenameItem>(command => received = command);
        var json = """[{ "key": "Ctrl+K Ctrl+R", "command": "item.rename", "args": { "Id": 7, "Title": "Groceries" } }]""";

        var set = KeyBindingSet.Load(json, registry);
        set.TryResolve(KeyChord.Parse("ctrl+k ctrl+r"), null, out var binding);
        registry.Invoke(binding!.Command, binding.Arguments);

        await Assert.That(received).IsEqualTo(new RenameItem(7, "Groceries"));
    }

    /// <summary>Checks that the first stroke of a multi-key chord is reported as the start of a chord, not resolved.</summary>
    [Test]
    public async Task The_first_stroke_of_a_multi_key_chord_is_a_prefix_and_does_not_resolve()
    {
        var json = """[{ "key": "Ctrl+K Ctrl+R", "command": "item.rename" }]""";

        var set = KeyBindingSet.Load(json, Registry());

        await Assert.That(set.TryResolve(KeyChord.Parse("Ctrl+K"), null, out _)).IsFalse();
        await Assert.That(set.IsPrefix(KeyChord.Parse("Ctrl+K"), null)).IsTrue();
        await Assert.That(set.IsPrefix(KeyChord.Parse("Ctrl+J"), null)).IsFalse();
    }

    /// <summary>Checks that a scoped binding wins in its scope and a global binding applies in every other scope.</summary>
    [Test]
    public async Task A_scoped_binding_wins_in_its_scope_and_global_bindings_apply_elsewhere()
    {
        var json = """
            [
              { "key": "F2", "command": "item.rename", "args": { "Id": 1 } },
              { "key": "F2", "command": "item.rename", "args": { "Id": 2 }, "scope": "list" }
            ]
            """;

        var set = KeyBindingSet.Load(json, Registry());
        set.TryResolve(KeyChord.Parse("F2"), "list", out var inList);
        set.TryResolve(KeyChord.Parse("F2"), "editor", out var inEditor);

        await Assert.That(inList!.Arguments.Get<int>("Id")).IsEqualTo(2);
        await Assert.That(inEditor!.Arguments.Get<int>("Id")).IsEqualTo(1);
        await Assert.That(set.Problems.Count).IsEqualTo(0);
    }

    /// <summary>Checks that a binding to a Command that is not registered is reported by name and does not resolve.</summary>
    [Test]
    public async Task A_binding_to_an_unregistered_command_is_reported_and_does_not_resolve()
    {
        var json = """[{ "key": "Ctrl+D", "command": "item.duplicate" }]""";

        var set = KeyBindingSet.Load(json, Registry());

        await Assert.That(set.Problems.Count).IsEqualTo(1);
        await Assert.That(set.Problems[0].Kind).IsEqualTo(KeyBindingProblemKind.UnknownCommand);
        await Assert.That(set.Problems[0].Message).Contains("item.duplicate");
        await Assert.That(set.TryResolve(KeyChord.Parse("Ctrl+D"), null, out _)).IsFalse();
    }

    /// <summary>Checks that two bindings for the same chord in the same scope are a conflict, and the first one keeps the chord.</summary>
    [Test]
    public async Task Two_bindings_for_the_same_chord_in_one_scope_are_a_conflict_and_the_first_wins()
    {
        var json = """
            [
              { "key": "Ctrl+R", "command": "item.rename", "args": { "Id": 1 } },
              { "key": "ctrl+r", "command": "item.rename", "args": { "Id": 2 } }
            ]
            """;

        var set = KeyBindingSet.Load(json, Registry());
        set.TryResolve(KeyChord.Parse("Ctrl+R"), null, out var binding);

        await Assert.That(set.Problems.Count).IsEqualTo(1);
        await Assert.That(set.Problems[0].Kind).IsEqualTo(KeyBindingProblemKind.Conflict);
        await Assert.That(set.Problems[0].Message).Contains("Ctrl+R");
        await Assert.That(binding!.Arguments.Get<int>("Id")).IsEqualTo(1);
    }

    /// <summary>Checks that a chord that is the start of another chord in the same scope is a conflict, since it would hide the longer one.</summary>
    [Test]
    public async Task A_chord_that_starts_another_chord_in_one_scope_is_a_conflict()
    {
        var json = """
            [
              { "key": "Ctrl+K Ctrl+R", "command": "item.rename", "args": { "Id": 1 } },
              { "key": "Ctrl+K", "command": "item.rename", "args": { "Id": 2 } }
            ]
            """;

        var set = KeyBindingSet.Load(json, Registry());

        await Assert.That(set.Problems.Count).IsEqualTo(1);
        await Assert.That(set.Problems[0].Kind).IsEqualTo(KeyBindingProblemKind.Conflict);
        await Assert.That(set.TryResolve(KeyChord.Parse("Ctrl+K"), null, out _)).IsFalse();
    }

    /// <summary>Checks that malformed entries are reported and the valid entries around them still load.</summary>
    [Test]
    public async Task Malformed_entries_are_reported_and_valid_entries_still_load()
    {
        var json = """
            [
              { "key": "Ctrl+Nope+", "command": "item.rename" },
              { "command": "item.rename" },
              { "key": "F2", "command": "item.rename", "args": { "Id": 4 } }
            ]
            """;

        var set = KeyBindingSet.Load(json, Registry());

        await Assert.That(set.Problems.Count).IsEqualTo(2);
        await Assert.That(set.Problems.All(static problem => problem.Kind == KeyBindingProblemKind.InvalidEntry)).IsTrue();
        await Assert.That(set.TryResolve(KeyChord.Parse("F2"), null, out _)).IsTrue();
    }

    /// <summary>Checks that data that is not a JSON array is reported instead of throwing.</summary>
    [Test]
    public async Task Data_that_is_not_a_json_array_is_reported()
    {
        var set = KeyBindingSet.Load("{ not json", Registry());

        await Assert.That(set.Problems.Count).IsEqualTo(1);
        await Assert.That(set.Problems[0].Kind).IsEqualTo(KeyBindingProblemKind.InvalidEntry);
    }

    /// <summary>Checks that <c>allowInTextInput</c> loads, defaults to false, and is reported when it is not a Boolean.</summary>
    [Test]
    public async Task The_allow_in_text_input_flag_loads_and_defaults_to_false()
    {
        var json = """
            [
              { "key": "Enter", "command": "item.rename", "allowInTextInput": true },
              { "key": "Tab", "command": "item.rename" },
              { "key": "Escape", "command": "item.rename", "allowInTextInput": "yes" }
            ]
            """;

        var set = KeyBindingSet.Load(json, Registry());
        set.TryResolve(KeyChord.Parse("Enter"), null, out var allowed);
        set.TryResolve(KeyChord.Parse("Tab"), null, out var plain);

        await Assert.That(allowed!.AllowInTextInput).IsTrue();
        await Assert.That(plain!.AllowInTextInput).IsFalse();
        await Assert.That(set.Problems.Count).IsEqualTo(1);
    }

    /// <summary>Checks that a binding of the user layer replaces a default binding of the same chord, without a conflict.</summary>
    [Test]
    public async Task A_user_binding_replaces_a_default_binding_of_the_same_chord()
    {
        var registry = TwoCommands();
        var defaults = KeyBindingSet.Load("""[{ "key": "Ctrl+R", "command": "item.rename" }]""", registry);
        var user = KeyBindingSet.Load("""[{ "key": "Ctrl+R", "command": "item.delete" }]""", registry);

        var layered = KeyBindingSet.Layer(registry, defaults, user);
        layered.TryResolve(KeyChord.Parse("Ctrl+R"), null, out var binding);

        await Assert.That(binding!.Command).IsEqualTo("item.delete");
        await Assert.That(layered.Problems.Count).IsEqualTo(0);
    }

    /// <summary>Checks that default bindings the user did not touch keep working.</summary>
    [Test]
    public async Task Default_bindings_the_user_did_not_change_still_resolve()
    {
        var registry = TwoCommands();
        var defaults = KeyBindingSet.Load("""[{ "key": "Ctrl+R", "command": "item.rename" }, { "key": "Ctrl+D", "command": "item.delete" }]""", registry);
        var user = KeyBindingSet.Load("""[{ "key": "Ctrl+R", "command": "item.delete" }]""", registry);

        var layered = KeyBindingSet.Layer(registry, defaults, user);

        await Assert.That(layered.TryResolve(KeyChord.Parse("Ctrl+D"), null, out var kept)).IsTrue();
        await Assert.That(kept!.Command).IsEqualTo("item.delete");
    }

    /// <summary>Checks that a user chord that starts, or extends, a default chord in the same scope takes it over.</summary>
    [Test]
    public async Task A_user_chord_that_overlaps_a_default_chord_takes_it_over()
    {
        var registry = TwoCommands();
        var defaults = KeyBindingSet.Load("""[{ "key": "Ctrl+K Ctrl+R", "command": "item.rename" }]""", registry);
        var user = KeyBindingSet.Load("""[{ "key": "Ctrl+K", "command": "item.delete" }]""", registry);

        var layered = KeyBindingSet.Layer(registry, defaults, user);

        await Assert.That(layered.TryResolve(KeyChord.Parse("Ctrl+K"), null, out var binding)).IsTrue();
        await Assert.That(binding!.Command).IsEqualTo("item.delete");
        await Assert.That(layered.TryResolve(KeyChord.Parse("Ctrl+K Ctrl+R"), null, out _)).IsFalse();
        await Assert.That(layered.IsPrefix(KeyChord.Parse("Ctrl+K"), null)).IsFalse();
        await Assert.That(layered.Problems.Count).IsEqualTo(0);
    }

    /// <summary>Checks that a user binding in one scope leaves a default binding of the same chord in another scope alone.</summary>
    [Test]
    public async Task A_user_binding_in_a_scope_leaves_the_default_in_another_scope()
    {
        var registry = TwoCommands();
        var defaults = KeyBindingSet.Load("""[{ "key": "Enter", "command": "item.rename" }]""", registry);
        var user = KeyBindingSet.Load("""[{ "key": "Enter", "command": "item.delete", "scope": "composer" }]""", registry);

        var layered = KeyBindingSet.Layer(registry, defaults, user);
        layered.TryResolve(KeyChord.Parse("Enter"), "composer", out var inScope);
        layered.TryResolve(KeyChord.Parse("Enter"), null, out var everywhere);

        await Assert.That(inScope!.Command).IsEqualTo("item.delete");
        await Assert.That(everywhere!.Command).IsEqualTo("item.rename");
    }

    /// <summary>Checks that the problems of both layers are kept, and that a conflict inside the user layer is still reported.</summary>
    [Test]
    public async Task Layering_keeps_the_problems_of_each_layer()
    {
        var registry = TwoCommands();
        var defaults = KeyBindingSet.Load("""[{ "key": "Ctrl+R", "command": "missing.command" }]""", registry);
        var user = KeyBindingSet.Load("""[{ "key": "Ctrl+D", "command": "item.delete" }, { "key": "Ctrl+D", "command": "item.rename" }]""", registry);

        var layered = KeyBindingSet.Layer(registry, defaults, user);

        await Assert.That(layered.Problems.Count).IsEqualTo(2);
        await Assert.That(layered.TryResolve(KeyChord.Parse("Ctrl+D"), null, out var binding)).IsTrue();
        await Assert.That(binding!.Command).IsEqualTo("item.delete");
    }

    /// <summary>Helper: a registry with two Commands.</summary>
    /// <returns>The registry.</returns>
    private static CommandRegistry TwoCommands()
    {
        var registry = Registry();
        registry.Register<DeleteItem>(static _ => { });

        return registry;
    }

    /// <summary>Creates a registry with the test Commands.</summary>
    /// <returns>The registry.</returns>
    private static CommandRegistry Registry()
    {
        var registry = new CommandRegistry();
        registry.Register<RenameItem>(static _ => { });

        return registry;
    }
}

/// <summary>Deletes an item from a list.</summary>
[Command("item.delete", Risk = CommandRisk.Reversible)]
public sealed partial record DeleteItem;
