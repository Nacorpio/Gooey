using System.Diagnostics;
using System.Text;
using Gooey.Commands;
using Gooey.Input;

namespace Gooey.Testing;

public sealed partial class HeadlessPlatform
{
    /// <summary>Gives every window a key Input Event.</summary>
    /// <param name="key">The key.</param>
    /// <param name="kind">Whether the key goes down or up. The default is <see cref="KeyEventKind.Down"/>.</param>
    /// <param name="modifiers">The modifier keys that are down. The default is <see cref="KeyModifiers.None"/>.</param>
    /// <param name="isRepeat">Whether the report repeats a key that is held down. The default is <see langword="false"/>.</param>
    public void SendKey(Key key, KeyEventKind kind = KeyEventKind.Down, KeyModifiers modifiers = KeyModifiers.None, bool isRepeat = false) =>
        SendInput(new InputEvent(new KeyInput(kind, key, default, modifiers, isRepeat, Stopwatch.GetTimestamp())));

    /// <summary>Gives every window a key down and then a key up, as a quick press of a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys that are down. The default is <see cref="KeyModifiers.None"/>.</param>
    public void PressKey(Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        SendKey(key, KeyEventKind.Down, modifiers);
        SendKey(key, KeyEventKind.Up, modifiers);
    }

    /// <summary>Gives every window the character Input Events that typing a text makes, one for each Unicode scalar value.</summary>
    /// <param name="text">The text, in which a surrogate pair is one character.</param>
    /// <param name="modifiers">The modifier keys that are down. The default is <see cref="KeyModifiers.None"/>.</param>
    public void SendText(ReadOnlySpan<char> text, KeyModifiers modifiers = KeyModifiers.None)
    {
        foreach (var character in text.EnumerateRunes())
            SendInput(new InputEvent(new KeyInput(KeyEventKind.Character, Key.None, character, modifiers, false, Stopwatch.GetTimestamp())));
    }
}
