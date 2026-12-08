namespace Gooey.Input;

/// <summary>What a pointer Input Event reports.</summary>
public enum PointerEventKind : byte
{
    /// <summary>The pointer moved, or hovers at a new place, and no button changed.</summary>
    Move,

    /// <summary>A button went down, or a finger or pen touched the screen. <see cref="PointerInput.Button"/> says which.</summary>
    Press,

    /// <summary>A button went up, or a finger or pen left the screen. <see cref="PointerInput.Button"/> says which.</summary>
    Release,

    /// <summary>The pointer left the window, so it is over no Element.</summary>
    Leave,

    /// <summary>The system took the pointer away, as when a touch becomes a gesture or the window loses capture, so a press in progress is void.</summary>
    Cancel,
}
