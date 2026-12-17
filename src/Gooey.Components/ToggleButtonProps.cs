using Gooey.Commands;

namespace Gooey.Components;

/// <summary>The values a caller gives a <see cref="ToggleButton"/>.</summary>
/// <remarks>
/// <para>
/// A Toggle Button switches the Boolean <see cref="IsChecked"/> each time it is invoked, by the pointer, Space or Enter,
/// then runs <see cref="OnToggle"/> through the Command registry of its window and then <see cref="OnToggleAction"/>
/// with the new value. The Signal is the source of truth: write it from elsewhere and the Button follows.
/// </para>
/// <para>
/// While it is off, the Button looks like <see cref="Variant"/> of a <see cref="Button"/>, and while it is on, like a
/// primary one, so the two states differ by more than a shade. The props are read once, when the Button is mounted.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var bold = new Signal&lt;bool&gt;(false);
/// var toggle = window.Mount(ToggleButton.Create, new ToggleButtonProps("Bold", bold) { IconName = "bold" });
/// </code>
/// </example>
/// <param name="Label">The text of the Button, which may be empty for a Button that holds only an icon, which then needs a <see cref="Name"/>.</param>
/// <param name="IsChecked">The value the Button toggles: <see langword="true"/> while it is on.</param>
public sealed record ToggleButtonProps(string Label, Signal<bool> IsChecked)
{
    /// <summary>Gets the Style Variant of the Button while it is off, which <see cref="ButtonVariants.Secondary"/> and <see cref="ButtonVariants.Ghost"/> suit. The default is <see cref="ButtonVariants.Secondary"/>.</summary>
    public StyleVariant Variant { get; init; } = ButtonVariants.Secondary;

    /// <summary>Gets the name of an icon, from the icon set, that fills the icon Slot in the color of the label, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public string? IconName { get; init; }

    /// <summary>Gets the Command that runs after the Button toggled, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public CommandInvocation? OnToggle { get; init; }

    /// <summary>Gets the action that runs after <see cref="OnToggle"/> and gets the new value, for what only changes the UI, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public Action<bool>? OnToggleAction { get; init; }

    /// <summary>Gets whether the Button starts disabled. The default is <see langword="false"/>.</summary>
    public bool IsDisabled { get; init; }

    /// <summary>Gets the name that screen readers and Agents hear, or <see langword="null"/> to use the label. The default is <see langword="null"/>.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the states the Button starts in, which a gallery of every state and the golden images use to show them without a pointer. The default is <see cref="InteractionState.Idle"/>.</summary>
    /// <remarks>Real input changes them as usual. <see cref="InteractionState.Disabled"/> also disables the Button.</remarks>
    public InteractionState InitialState { get; init; }

    /// <summary>Gets what the Button declares for the Automation Tree at the start: a toggle button with its name, checked when <see cref="IsChecked"/> is, and disabled when it starts disabled.</summary>
    public AutomationDeclaration Automation => new(AutomationRole.ToggleButton, Name ?? Label,
        (IsDisabled ? AutomationStates.Disabled : AutomationStates.None) | (IsChecked.Value ? AutomationStates.Checked : AutomationStates.None));
}
