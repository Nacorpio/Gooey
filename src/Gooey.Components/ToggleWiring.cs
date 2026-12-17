using Gooey.Commands;

namespace Gooey.Components;

/// <summary>Connects what a toggle Component does when its value changes: the Command first, then the lambda.</summary>
internal static class ToggleWiring
{
    /// <summary>Runs a Command, and then an action that gets the new value, whenever a <see cref="Toggleable"/> toggles.</summary>
    /// <param name="setup">The setup of the Component, whose Environment holds the Command registry.</param>
    /// <param name="toggleable">The Behavior.</param>
    /// <param name="command">The Command, or <see langword="null"/> for none.</param>
    /// <param name="action">The action, or <see langword="null"/> for none.</param>
    public static void Connect(ComponentSetup setup, Toggleable toggleable, CommandInvocation? command, Action<bool>? action)
    {
        if (command is null && action is null)
            return;

        var registry = command is null ? null : setup.Environment.Get<CommandRegistry>();
        toggleable.Toggled += isChecked =>
        {
            command?.Invoke(registry!);
            action?.Invoke(isChecked);
        };
    }
}
