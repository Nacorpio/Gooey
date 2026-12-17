using Gooey.Commands;

namespace Gooey.Components;

/// <summary>The values a caller gives an <see cref="IconButton"/>.</summary>
/// <remarks>
/// <para>
/// An Icon Button has no text, so it cannot say what it does: <paramref name="Name"/> is required, and it is what screen
/// readers and Agents hear and what the Automation Tree reports. It is also what a Tooltip will show. Everything else
/// is the same as for a <see cref="Button"/>: it invokes from the pointer, Enter and Space, runs <see cref="OnInvoke"/>
/// through the Command registry of its window and then <see cref="OnInvokeAction"/>, and is styled by the Style
/// Variants of <see cref="ButtonVariants"/>.
/// </para>
/// <para>
/// The props are read once, when the Icon Button is mounted. Enable or disable a mounted one with
/// <see cref="Element.IsEnabled"/> of the Element <see cref="IconButton.Create"/> returned.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var copy = window.Mount(IconButton.Create, new IconButtonProps("copy", "Copy code") { OnInvoke = CommandInvocation.Of&lt;CopyCode&gt;() });
/// </code>
/// </example>
/// <param name="IconName">The name of the icon in the icon set, such as <c>copy</c>.</param>
/// <param name="Name">The accessible name, which says what the Button does, such as <c>Copy code</c>. It must not be empty.</param>
public sealed record IconButtonProps(string IconName, string Name)
{
    /// <summary>Gets the Style Variant of the Button. The default is <see cref="ButtonVariants.Ghost"/>.</summary>
    public StyleVariant Variant { get; init; } = ButtonVariants.Ghost;

    /// <summary>Gets the Command that runs when the Button is invoked, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public CommandInvocation? OnInvoke { get; init; }

    /// <summary>Gets the action that runs after <see cref="OnInvoke"/>, for what only changes the UI, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    public Action? OnInvokeAction { get; init; }

    /// <summary>Gets whether the Button starts disabled. The default is <see langword="false"/>.</summary>
    public bool IsDisabled { get; init; }

    /// <summary>Gets the states the Button starts in, which a gallery of every state and the golden images use to show them without a pointer. The default is <see cref="InteractionState.Idle"/>.</summary>
    /// <remarks>Real input changes them as usual. <see cref="InteractionState.Disabled"/> also disables the Button.</remarks>
    public InteractionState InitialState { get; init; }

    /// <summary>Gets what the Button declares for the Automation Tree: a button with its <see cref="Name"/>, disabled when it starts disabled.</summary>
    public AutomationDeclaration Automation => new(AutomationRole.Button, Name, IsDisabled ? AutomationStates.Disabled : AutomationStates.None);
}
