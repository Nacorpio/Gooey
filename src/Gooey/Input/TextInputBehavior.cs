namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that marks the Element it is attached to as taking text, so typing keys are not taken by Key Bindings while it has focus.</summary>
/// <remarks>
/// <para>
/// While an Element with this Behavior has focus, a key that is part of typing (a letter, a digit, punctuation, Space, Enter, Backspace, Delete or an arrow, without Ctrl, Alt or Meta) is left to the Element, unless the Key Binding for it sets <see cref="Commands.KeyBinding.AllowInTextInput"/>. Shortcuts with Ctrl, Alt or Meta and the function keys still reach their Commands. It handles no Input Event itself.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// field.AddBehavior(new TextInputBehavior());
/// </code>
/// </example>
public sealed class TextInputBehavior : Behavior
{
    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
    }
}
