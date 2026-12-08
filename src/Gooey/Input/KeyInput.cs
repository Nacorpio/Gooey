using System.Text;
using Gooey.Commands;

namespace Gooey.Input;

/// <summary>One report of the keyboard: a key went down or up, or a character was typed.</summary>
/// <remarks>
/// <para>
/// A key press makes a down report, then, when it types text, a character report, and an up report when the key is
/// released. A key that is held down sends a down report with <see cref="IsRepeat"/> set at the rate of the keyboard.
/// The character of a character report is a whole Unicode scalar value, so a surrogate pair of UTF-16 arrives as one
/// <see cref="Rune"/>: no string is made to deliver a key. Control characters, such as the ones Enter, Tab and Escape
/// type, are never character reports; read those keys from the down report.
/// </para>
/// <para>
/// Text that an input method composes is not part of this report.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// field.Intercept&lt;KeyInput&gt;(static (in KeyInput key, ref InputContext context) =&gt;
/// {
///     if (key.Kind == KeyEventKind.Down &amp;&amp; key.Key == Key.Escape)
///         context.Handle();
/// });
/// </code>
/// </example>
/// <param name="Kind">What the report says.</param>
/// <param name="Key">The key, from a layout-independent set, or <see cref="Input.Key.None"/> for a character report.</param>
/// <param name="Character">The character that was typed, for <see cref="KeyEventKind.Character"/>, and the default value (U+0000) otherwise.</param>
/// <param name="Modifiers">The modifier keys that are down.</param>
/// <param name="IsRepeat">Whether the key is held down and this is a repeat of its down report, not its first.</param>
/// <param name="Timestamp">The <see cref="System.Diagnostics.Stopwatch"/> timestamp at which the platform received the report.</param>
public readonly record struct KeyInput(
    KeyEventKind Kind,
    Key Key,
    Rune Character = default,
    KeyModifiers Modifiers = KeyModifiers.None,
    bool IsRepeat = false,
    long Timestamp = 0) : IInputCase<KeyInput>
{
    /// <summary>Gets the key and the modifier keys as a key stroke, to resolve against Key Bindings.</summary>
    /// <remarks>It uses the static name of the key, so it allocates nothing.</remarks>
    public KeyStroke Stroke => new(Modifiers, KeyNames.GetName(Key));

    /// <inheritdoc/>
    public static bool TryGet(in InputEvent input, out KeyInput value) => input.TryGetValue(out value);
}
