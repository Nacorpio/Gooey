namespace Gooey.Components;

/// <summary>The values a caller gives a <see cref="Button"/>.</summary>
/// <remarks>
/// <para>
/// A Button invokes the same way from the pointer, Enter, Space and <see cref="Pressable.Invoke"/>: it runs
/// <see cref="OnInvoke"/> through the Command registry of its window, and then <see cref="OnInvokeAction"/>.
/// Use a Command for what an app does, so Key Bindings, the Command Palette and Agents run it too, and a lambda only for
/// what changes the UI, such as opening an Expander.
/// </para>
/// <para>
/// The props are read once, when the Button is mounted. Enable or disable a mounted Button with
/// <see cref="Element.IsEnabled"/> of the Element <see cref="Button.Create"/> returned.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var props = new ButtonProps("Save") { Variant = ButtonVariants.Primary, OnInvoke = CommandInvocation.Of&lt;SaveDocument&gt;() };
/// var button = window.Mount(Button.Create, props);
/// </code>
/// </example>
/// <param name="Label">The text of the Button, which may be empty for a Button that holds only an icon, which then needs a <see cref="Name"/>.</param>
public sealed record ButtonProps(string Label)
{
    /// <summary>Gets the Style Variant of the Button. The default is <see cref="ButtonVariants.Secondary"/>.</summary>
    public StyleVariant Variant { get; init; } = ButtonVariants.Secondary;

    /// <summary>Gets what fills the icon Slot before the label, which receives the Element of the Slot, or <see langword="null"/> for no icon. The default is <see langword="null"/>.</summary>
    /// <remarks>It runs while the Button is mounted, and adds any Element to the Slot, such as an <c>Image</c> or the glyph of the icon font.</remarks>
    public Action<Element>? Icon { get; init; }

    /// <summary>Gets the name of an icon, from the icon set, that fills the icon Slot in the color of the label, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    /// <remarks>The glyph follows every state and Style Variant of the Button, which an Element added by <see cref="Icon"/> does not. With an empty label, the Button is a square that holds only the icon, as <see cref="IconButton"/> is.</remarks>
    public string? IconName { get; init; }

    /// <summary>Gets the Command that runs when the Button is invoked, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public CommandInvocation? OnInvoke { get; init; }

    /// <summary>Gets the action that runs after <see cref="OnInvoke"/>, for what only changes the UI, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public Action? OnInvokeAction { get; init; }

    /// <summary>Gets whether the Button starts disabled. The default is <see langword="false"/>.</summary>
    public bool IsDisabled { get; init; }

    /// <summary>Gets the name that screen readers and Agents hear, or <see langword="null"/> to use the label. The default is <see langword="null"/>.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the states the Button starts in, which a gallery of every state and the golden images use to show them without a pointer. The default is <see cref="InteractionState.Idle"/>.</summary>
    /// <remarks>Real input changes them as usual. <see cref="InteractionState.Disabled"/> also disables the Button.</remarks>
    public InteractionState InitialState { get; init; }

    /// <summary>Gets what the Button declares for the Automation Tree: a button with its name, disabled when it starts disabled.</summary>
    public AutomationDeclaration Automation => new(AutomationRole.Button, Name ?? Label, IsDisabled ? AutomationStates.Disabled : AutomationStates.None);
}
