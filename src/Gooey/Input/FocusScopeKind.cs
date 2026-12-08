namespace Gooey.Input;

/// <summary>How an Element groups the focusable Elements inside it, as <see cref="Element.FocusScope"/> sets it.</summary>
public enum FocusScopeKind : byte
{
    /// <summary>The Element is not a focus scope: the focusable Elements inside it are stops of the Tab order like any others.</summary>
    None = 0,

    /// <summary>The Elements inside are one stop of the Tab order, and the arrow keys move focus among them, as in a toolbar or a list.</summary>
    Group = 1,

    /// <summary>The Tab order cycles among the Elements inside and never leaves them, as a dialog needs, and focus returns to the Element that had it when the scope ends.</summary>
    Trap = 2,
}
