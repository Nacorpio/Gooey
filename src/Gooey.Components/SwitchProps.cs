using Gooey.Commands;

namespace Gooey.Components;

/// <summary>The values a caller gives a <see cref="Switch"/>.</summary>
/// <remarks>
/// <para>
/// A Switch switches the Boolean <see cref="IsChecked"/> each time it is invoked, by the pointer on the track or the
/// label or by Space, then runs <see cref="OnToggle"/> through the Command registry of its window and then
/// <see cref="OnToggleAction"/> with the new value. Enter does nothing. The Signal is the source of truth: write it from
/// elsewhere and the Switch follows. Use a Switch for a setting that takes effect at once, and a Checkbox for a choice
/// that waits for a confirmation. The props are read once, when the Switch is mounted.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var wifi = new Signal&lt;bool&gt;(true);
/// var toggle = window.Mount(Switch.Create, new SwitchProps("Wi-Fi", wifi));
/// </code>
/// </example>
/// <param name="Label">The text beside the track, which may be empty for a track alone, which then needs a <see cref="Name"/>.</param>
/// <param name="IsChecked">The value the Switch toggles: <see langword="true"/> while it is on.</param>
public sealed record SwitchProps(string Label, Signal<bool> IsChecked)
{
    /// <summary>Gets the Command that runs after the Switch toggled, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public CommandInvocation? OnToggle { get; init; }

    /// <summary>Gets the action that runs after <see cref="OnToggle"/> and gets the new value, for what only changes the UI, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public Action<bool>? OnToggleAction { get; init; }

    /// <summary>Gets whether the Switch starts disabled. The default is <see langword="false"/>.</summary>
    public bool IsDisabled { get; init; }

    /// <summary>Gets the name that screen readers and Agents hear, or <see langword="null"/> to use the label. The default is <see langword="null"/>.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the states the Switch starts in, which a gallery of every state and the golden images use to show them without a pointer. The default is <see cref="InteractionState.Idle"/>.</summary>
    /// <remarks>Real input changes them as usual. <see cref="InteractionState.Disabled"/> also disables the Switch.</remarks>
    public InteractionState InitialState { get; init; }

    /// <summary>Gets what the Switch declares for the Automation Tree at the start: a switch with its name, checked when it is on, and disabled when it starts disabled.</summary>
    public AutomationDeclaration Automation => new(AutomationRole.Switch, Name ?? Label,
        (IsDisabled ? AutomationStates.Disabled : AutomationStates.None) | (IsChecked.Value ? AutomationStates.Checked : AutomationStates.None));
}
