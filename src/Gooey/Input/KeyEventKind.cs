namespace Gooey.Input;

/// <summary>What a <see cref="KeyInput"/> says.</summary>
public enum KeyEventKind : byte
{
    /// <summary>A key went down, or is held down and repeats. <see cref="KeyInput.IsRepeat"/> tells which.</summary>
    Down,

    /// <summary>A key came up.</summary>
    Up,

    /// <summary>The keyboard typed a character, which is the text of <see cref="KeyInput.Character"/>. It follows the key down that made it.</summary>
    Character,
}
