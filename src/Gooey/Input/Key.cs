namespace Gooey.Input;

/// <summary>A key of the keyboard, named by what it is and not by the character the active keyboard layout makes of it.</summary>
/// <remarks>
/// <para>
/// A <see cref="Key"/> is what <c>KeyStroke.Key</c> of a Key Binding names, so <c>Ctrl+S</c> is bound to
/// <see cref="S"/> whatever the layout. <see cref="KeyNames.GetName(Key)"/> gives the name and
/// <see cref="KeyNames.TryParse(ReadOnlySpan{char}, out Key)"/> reads it back. The name is the name of the member, except
/// the digit keys, which are named <c>0</c> to <c>9</c>. The letters name the key that carries that letter on a US
/// layout, and the punctuation keys are named by their meaning on a US layout. A key that is not in this set arrives
/// as <see cref="Unknown"/>.
/// </para>
/// <para>
/// The text a key types is not part of the key: it arrives as a character <see cref="KeyInput"/>.
/// </para>
/// </remarks>
public enum Key : byte
{
    /// <summary>No key: a character <see cref="KeyInput"/> carries text and no key.</summary>
    None,

    /// <summary>A key that is not in this set.</summary>
    Unknown,

    /// <summary>The A key.</summary>
    A,

    /// <summary>The B key.</summary>
    B,

    /// <summary>The C key.</summary>
    C,

    /// <summary>The D key.</summary>
    D,

    /// <summary>The E key.</summary>
    E,

    /// <summary>The F key.</summary>
    F,

    /// <summary>The G key.</summary>
    G,

    /// <summary>The H key.</summary>
    H,

    /// <summary>The I key.</summary>
    I,

    /// <summary>The J key.</summary>
    J,

    /// <summary>The K key.</summary>
    K,

    /// <summary>The L key.</summary>
    L,

    /// <summary>The M key.</summary>
    M,

    /// <summary>The N key.</summary>
    N,

    /// <summary>The O key.</summary>
    O,

    /// <summary>The P key.</summary>
    P,

    /// <summary>The Q key.</summary>
    Q,

    /// <summary>The R key.</summary>
    R,

    /// <summary>The S key.</summary>
    S,

    /// <summary>The T key.</summary>
    T,

    /// <summary>The U key.</summary>
    U,

    /// <summary>The V key.</summary>
    V,

    /// <summary>The W key.</summary>
    W,

    /// <summary>The X key.</summary>
    X,

    /// <summary>The Y key.</summary>
    Y,

    /// <summary>The Z key.</summary>
    Z,

    /// <summary>The 0 key of the top row, named <c>0</c>.</summary>
    D0,

    /// <summary>The 1 key of the top row, named <c>1</c>.</summary>
    D1,

    /// <summary>The 2 key of the top row, named <c>2</c>.</summary>
    D2,

    /// <summary>The 3 key of the top row, named <c>3</c>.</summary>
    D3,

    /// <summary>The 4 key of the top row, named <c>4</c>.</summary>
    D4,

    /// <summary>The 5 key of the top row, named <c>5</c>.</summary>
    D5,

    /// <summary>The 6 key of the top row, named <c>6</c>.</summary>
    D6,

    /// <summary>The 7 key of the top row, named <c>7</c>.</summary>
    D7,

    /// <summary>The 8 key of the top row, named <c>8</c>.</summary>
    D8,

    /// <summary>The 9 key of the top row, named <c>9</c>.</summary>
    D9,

    /// <summary>The F1 key.</summary>
    F1,

    /// <summary>The F2 key.</summary>
    F2,

    /// <summary>The F3 key.</summary>
    F3,

    /// <summary>The F4 key.</summary>
    F4,

    /// <summary>The F5 key.</summary>
    F5,

    /// <summary>The F6 key.</summary>
    F6,

    /// <summary>The F7 key.</summary>
    F7,

    /// <summary>The F8 key.</summary>
    F8,

    /// <summary>The F9 key.</summary>
    F9,

    /// <summary>The F10 key.</summary>
    F10,

    /// <summary>The F11 key.</summary>
    F11,

    /// <summary>The F12 key.</summary>
    F12,

    /// <summary>The F13 key.</summary>
    F13,

    /// <summary>The F14 key.</summary>
    F14,

    /// <summary>The F15 key.</summary>
    F15,

    /// <summary>The F16 key.</summary>
    F16,

    /// <summary>The F17 key.</summary>
    F17,

    /// <summary>The F18 key.</summary>
    F18,

    /// <summary>The F19 key.</summary>
    F19,

    /// <summary>The F20 key.</summary>
    F20,

    /// <summary>The F21 key.</summary>
    F21,

    /// <summary>The F22 key.</summary>
    F22,

    /// <summary>The F23 key.</summary>
    F23,

    /// <summary>The F24 key.</summary>
    F24,

    /// <summary>The Enter key, on the main block and on the numeric keypad.</summary>
    Enter,

    /// <summary>The Escape key.</summary>
    Escape,

    /// <summary>The Tab key.</summary>
    Tab,

    /// <summary>The space bar.</summary>
    Space,

    /// <summary>The Backspace key.</summary>
    Backspace,

    /// <summary>The Delete key.</summary>
    Delete,

    /// <summary>The Insert key.</summary>
    Insert,

    /// <summary>The Home key.</summary>
    Home,

    /// <summary>The End key.</summary>
    End,

    /// <summary>The Page Up key.</summary>
    PageUp,

    /// <summary>The Page Down key.</summary>
    PageDown,

    /// <summary>The left arrow key.</summary>
    Left,

    /// <summary>The right arrow key.</summary>
    Right,

    /// <summary>The up arrow key.</summary>
    Up,

    /// <summary>The down arrow key.</summary>
    Down,

    /// <summary>A Shift key, either one.</summary>
    Shift,

    /// <summary>A Control key, either one.</summary>
    Control,

    /// <summary>An Alt key, either one.</summary>
    Alt,

    /// <summary>A Windows or Command key, either one.</summary>
    Meta,

    /// <summary>The Caps Lock key.</summary>
    CapsLock,

    /// <summary>The Num Lock key.</summary>
    NumLock,

    /// <summary>The Scroll Lock key.</summary>
    ScrollLock,

    /// <summary>The Print Screen key.</summary>
    PrintScreen,

    /// <summary>The Pause key.</summary>
    Pause,

    /// <summary>The context menu key.</summary>
    ContextMenu,

    /// <summary>The 0 key of the numeric keypad.</summary>
    NumPad0,

    /// <summary>The 1 key of the numeric keypad.</summary>
    NumPad1,

    /// <summary>The 2 key of the numeric keypad.</summary>
    NumPad2,

    /// <summary>The 3 key of the numeric keypad.</summary>
    NumPad3,

    /// <summary>The 4 key of the numeric keypad.</summary>
    NumPad4,

    /// <summary>The 5 key of the numeric keypad.</summary>
    NumPad5,

    /// <summary>The 6 key of the numeric keypad.</summary>
    NumPad6,

    /// <summary>The 7 key of the numeric keypad.</summary>
    NumPad7,

    /// <summary>The 8 key of the numeric keypad.</summary>
    NumPad8,

    /// <summary>The 9 key of the numeric keypad.</summary>
    NumPad9,

    /// <summary>The multiply key of the numeric keypad.</summary>
    NumPadMultiply,

    /// <summary>The add key of the numeric keypad.</summary>
    NumPadAdd,

    /// <summary>The subtract key of the numeric keypad.</summary>
    NumPadSubtract,

    /// <summary>The decimal key of the numeric keypad.</summary>
    NumPadDecimal,

    /// <summary>The divide key of the numeric keypad.</summary>
    NumPadDivide,

    /// <summary>The semicolon key, which is the <c>;</c> and <c>:</c> key on a US layout.</summary>
    Semicolon,

    /// <summary>The equals key, which is the <c>=</c> and <c>+</c> key on a US layout.</summary>
    Equals,

    /// <summary>The comma key, which is the <c>,</c> and <c>&lt;</c> key on a US layout.</summary>
    Comma,

    /// <summary>The minus key, which is the <c>-</c> and <c>_</c> key on a US layout.</summary>
    Minus,

    /// <summary>The period key, which is the <c>.</c> and <c>&gt;</c> key on a US layout.</summary>
    Period,

    /// <summary>The slash key, which is the <c>/</c> and <c>?</c> key on a US layout.</summary>
    Slash,

    /// <summary>The backquote key, which is the <c>`</c> and <c>~</c> key on a US layout.</summary>
    Backquote,

    /// <summary>The left bracket key, which is the <c>[</c> and <c>{</c> key on a US layout.</summary>
    LeftBracket,

    /// <summary>The backslash key, which is the <c>\</c> and <c>|</c> key on a US layout.</summary>
    Backslash,

    /// <summary>The right bracket key, which is the <c>]</c> and <c>}</c> key on a US layout.</summary>
    RightBracket,

    /// <summary>The quote key, which is the <c>'</c> and <c>"</c> key on a US layout.</summary>
    Quote,
}
