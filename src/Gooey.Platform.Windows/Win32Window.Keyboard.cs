using System.Diagnostics;
using System.Text;
using Gooey.Commands;
using Gooey.Input;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Platform.Windows;

internal sealed unsafe partial class Win32Window
{
    /// <summary>The high surrogate of a character that arrives as two <c>WM_CHAR</c> messages, or zero when none is waiting for its low surrogate.</summary>
    private char _highSurrogate;

    /// <summary>Converts a key message to an Input Event and passes it on.</summary>
    /// <param name="message">The message: key down or up, with or without the system flag that Alt sets.</param>
    /// <param name="wParam">The first message parameter, which holds the virtual key.</param>
    /// <param name="lParam">The second message parameter, which holds the repeat count and the flags.</param>
    private void ForwardKey(uint message, WPARAM wParam, LPARAM lParam)
    {
        var isUp = message is WM.WM_KEYUP or WM.WM_SYSKEYUP;

        // Bit 30 says the key was down already, which makes a down message a repeat.
        var isRepeat = !isUp && ((nuint)lParam & (1u << 30)) != 0;
        var key = MapKey((uint)wParam);

        _events.OnInput(new InputEvent(new KeyInput(isUp ? KeyEventKind.Up : KeyEventKind.Down, key, default, ReadModifiers(), isRepeat, Stopwatch.GetTimestamp())));
    }

    /// <summary>Converts a <c>WM_CHAR</c> message to an Input Event and passes it on, joining a surrogate pair into one character.</summary>
    /// <param name="wParam">The first message parameter, which holds one UTF-16 code unit.</param>
    private void ForwardCharacter(WPARAM wParam)
    {
        var unit = (char)(ushort)wParam;
        if (char.IsHighSurrogate(unit))
        {
            _highSurrogate = unit;

            return;
        }

        Rune character;
        if (char.IsLowSurrogate(unit))
        {
            var high = _highSurrogate;
            _highSurrogate = '\0';
            if (high == '\0' || !Rune.TryCreate(high, unit, out character))
                return;
        }
        else
        {
            _highSurrogate = '\0';

            // Control characters are what Enter, Tab, Escape, Backspace and Ctrl with a letter type; those keys arrive as key reports.
            if (!Rune.TryCreate(unit, out character) || Rune.IsControl(character))
                return;
        }

        _events.OnInput(new InputEvent(new KeyInput(KeyEventKind.Character, Key.None, character, ReadModifiers(), false, Stopwatch.GetTimestamp())));
    }

    /// <summary>Reads which modifier keys are down.</summary>
    /// <returns>The modifier keys.</returns>
    private static KeyModifiers ReadModifiers()
    {
        var modifiers = KeyModifiers.None;
        if (GetKeyState(VK.VK_CONTROL) < 0)
            modifiers |= KeyModifiers.Ctrl;
        if (GetKeyState(VK.VK_MENU) < 0)
            modifiers |= KeyModifiers.Alt;
        if (GetKeyState(VK.VK_SHIFT) < 0)
            modifiers |= KeyModifiers.Shift;
        if (GetKeyState(VK.VK_LWIN) < 0 || GetKeyState(VK.VK_RWIN) < 0)
            modifiers |= KeyModifiers.Meta;

        return modifiers;
    }

    /// <summary>Maps a Windows virtual-key code to a key of the layout-independent set.</summary>
    /// <param name="virtualKey">The virtual-key code.</param>
    /// <returns>The key, or <see cref="Key.Unknown"/> when it is not in the set.</returns>
    /// <remarks>
    /// <para>
    /// The codes of the letters and digits are the ones Windows gives for the character of the active layout, so on a
    /// layout that has the letter elsewhere the key reports that letter. The punctuation keys are mapped from the OEM codes,
    /// which Windows assigns by the character of the layout too, so their names are those of a US layout.
    /// </para>
    /// </remarks>
    internal static Key MapKey(uint virtualKey)
    {
        return virtualKey switch
        {
            >= 0x41 and <= 0x5A => (Key)((int)Key.A + (int)(virtualKey - 0x41)),
            >= 0x30 and <= 0x39 => (Key)((int)Key.D0 + (int)(virtualKey - 0x30)),
            >= 0x70 and <= 0x87 => (Key)((int)Key.F1 + (int)(virtualKey - 0x70)),
            >= 0x60 and <= 0x69 => (Key)((int)Key.NumPad0 + (int)(virtualKey - 0x60)),
            0x08 => Key.Backspace,
            0x09 => Key.Tab,
            0x0D => Key.Enter,
            0x10 or 0xA0 or 0xA1 => Key.Shift,
            0x11 or 0xA2 or 0xA3 => Key.Control,
            0x12 or 0xA4 or 0xA5 => Key.Alt,
            0x13 => Key.Pause,
            0x14 => Key.CapsLock,
            0x1B => Key.Escape,
            0x20 => Key.Space,
            0x21 => Key.PageUp,
            0x22 => Key.PageDown,
            0x23 => Key.End,
            0x24 => Key.Home,
            0x25 => Key.Left,
            0x26 => Key.Up,
            0x27 => Key.Right,
            0x28 => Key.Down,
            0x2C => Key.PrintScreen,
            0x2D => Key.Insert,
            0x2E => Key.Delete,
            0x5B or 0x5C => Key.Meta,
            0x5D => Key.ContextMenu,
            0x6A => Key.NumPadMultiply,
            0x6B => Key.NumPadAdd,
            0x6D => Key.NumPadSubtract,
            0x6E => Key.NumPadDecimal,
            0x6F => Key.NumPadDivide,
            0x90 => Key.NumLock,
            0x91 => Key.ScrollLock,
            0xBA => Key.Semicolon,
            0xBB => Key.Equals,
            0xBC => Key.Comma,
            0xBD => Key.Minus,
            0xBE => Key.Period,
            0xBF => Key.Slash,
            0xC0 => Key.Backquote,
            0xDB => Key.LeftBracket,
            0xDC => Key.Backslash,
            0xDD => Key.RightBracket,
            0xDE => Key.Quote,
            _ => Key.Unknown,
        };
    }
}
