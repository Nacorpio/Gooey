using Gooey.Commands;

namespace Gooey.Components;

/// <summary>The values a caller gives a <see cref="Checkbox"/>.</summary>
/// <remarks>
/// <para>
/// A Checkbox switches the Boolean <see cref="IsChecked"/> each time it is invoked, by the pointer on the box or the label
/// or by Space, then runs <see cref="OnToggle"/> through the Command registry of its window and then
/// <see cref="OnToggleAction"/> with the new value. Enter does nothing, so it reaches a default button. The Signals are
/// the source of truth: write one from elsewhere and the Checkbox follows.
/// </para>
/// <para>
/// While <see cref="IsMixed"/> is <see langword="true"/> the Checkbox shows a dash, as a Checkbox that stands for a
/// group of which only some are checked does. Toggling it clears the mixed flag and checks it. The props are read once,
/// when the Checkbox is mounted.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var agree = new Signal&lt;bool&gt;(false);
/// var checkbox = window.Mount(Checkbox.Create, new CheckboxProps("I agree", agree));
/// </code>
/// </example>
/// <param name="Label">The text beside the box, which may be empty for a box alone, which then needs a <see cref="Name"/>.</param>
/// <param name="IsChecked">The value the Checkbox toggles: <see langword="true"/> while it is checked.</param>
public sealed record CheckboxProps(string Label, Signal<bool> IsChecked)
{
    /// <summary>Gets the flag that makes the Checkbox mixed while it is <see langword="true"/>, or <see langword="null"/> for a Checkbox that is never mixed. The default is <see langword="null"/>.</summary>
    public Signal<bool>? IsMixed { get; init; }

    /// <summary>Gets the Command that runs after the Checkbox toggled, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public CommandInvocation? OnToggle { get; init; }

    /// <summary>Gets the action that runs after <see cref="OnToggle"/> and gets the new value, for what only changes the UI, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public Action<bool>? OnToggleAction { get; init; }

    /// <summary>Gets whether the Checkbox starts disabled. The default is <see langword="false"/>.</summary>
    public bool IsDisabled { get; init; }

    /// <summary>Gets the name that screen readers and Agents hear, or <see langword="null"/> to use the label. The default is <see langword="null"/>.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the states the Checkbox starts in, which a gallery of every state and the golden images use to show them without a pointer. The default is <see cref="InteractionState.Idle"/>.</summary>
    /// <remarks>Real input changes them as usual. <see cref="InteractionState.Disabled"/> also disables the Checkbox.</remarks>
    public InteractionState InitialState { get; init; }

    /// <summary>Gets what the Checkbox declares for the Automation Tree at the start: a checkbox with its name, checked or mixed as its Signals say, and disabled when it starts disabled.</summary>
    public AutomationDeclaration Automation => new(AutomationRole.Checkbox, Name ?? Label,
        (IsDisabled ? AutomationStates.Disabled : AutomationStates.None) | (IsMixed?.Value == true ? AutomationStates.Mixed : IsChecked.Value ? AutomationStates.Checked : AutomationStates.None));
}
