using Gooey.Commands;

/// <summary>Tests registering Command handlers and invoking Commands by name.</summary>
public sealed class CommandRegistryTests
{
    /// <summary>Checks that invoking a Command by name builds the record from its arguments and runs the handler.</summary>
    [Test]
    public async Task Invoking_a_command_by_name_runs_its_handler_with_the_arguments()
    {
        var registry = new CommandRegistry();
        RenameItem? received = null;
        registry.Register<RenameItem>(command => received = command);

        registry.Invoke("item.rename", new(new Dictionary<string, object?> { ["Id"] = 7, ["Title"] = "Groceries" }));

        await Assert.That(received).IsEqualTo(new RenameItem(7, "Groceries"));
    }

    /// <summary>Checks that an optional argument left out takes the parameter's default value.</summary>
    [Test]
    public async Task An_optional_argument_left_out_takes_its_default_value()
    {
        var registry = new CommandRegistry();
        RenameItem? received = null;
        registry.Register<RenameItem>(command => received = command);

        registry.Invoke("item.rename", new(new Dictionary<string, object?> { ["Id"] = 3 }));

        await Assert.That(received).IsEqualTo(new RenameItem(3, "Untitled"));
    }

    /// <summary>Checks that a registered Command's registry entry carries its name and Command Risk.</summary>
    [Test]
    public async Task A_registered_command_has_an_entry_with_its_name_and_risk()
    {
        var registry = new CommandRegistry();
        registry.Register<RenameItem>(static _ => { });

        var found = registry.TryGetDescriptor("item.rename", out var descriptor);

        await Assert.That(found).IsTrue();
        await Assert.That(descriptor!.Name).IsEqualTo("item.rename");
        await Assert.That(descriptor.Risk).IsEqualTo(CommandRisk.Reversible);
    }

    /// <summary>Checks that invoking a name with no registered Command fails with the name in the message.</summary>
    [Test]
    public async Task Invoking_an_unknown_name_throws()
    {
        var registry = new CommandRegistry();

        var invoke = () => registry.Invoke("item.unknown", CommandArguments.Empty);

        await Assert.That(invoke).Throws<ArgumentException>().WithMessageContaining("item.unknown");
    }

    /// <summary>Checks that a missing required argument fails with the parameter name in the message.</summary>
    [Test]
    public async Task A_missing_required_argument_throws()
    {
        var registry = new CommandRegistry();
        registry.Register<RenameItem>(static _ => { });

        var invoke = () => registry.Invoke("item.rename", CommandArguments.Empty);

        await Assert.That(invoke).Throws<ArgumentException>().WithMessageContaining("Id");
    }
}

/// <summary>Renames an item in a list.</summary>
/// <param name="Id">The ID of the item.</param>
/// <param name="Title">The new title.</param>
[Command("item.rename", Risk = CommandRisk.Reversible)]
public sealed partial record RenameItem(int Id, string Title = "Untitled");
