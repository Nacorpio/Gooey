namespace Gooey.Input;

/// <summary>The buttons of a pointer. They combine: a mouse can hold the left and the right button at once.</summary>
[Flags]
public enum PointerButtons : byte
{
    /// <summary>No button.</summary>
    None = 0,

    /// <summary>The primary button: the left mouse button, the contact of a finger or the tip of a pen.</summary>
    Primary = 1,

    /// <summary>The secondary button: the right mouse button or the barrel button of a pen.</summary>
    Secondary = 2,

    /// <summary>The middle mouse button, usually the wheel.</summary>
    Middle = 4,

    /// <summary>The back button of a mouse.</summary>
    Back = 8,

    /// <summary>The forward button of a mouse.</summary>
    Forward = 16,

    /// <summary>The eraser end of a pen.</summary>
    Eraser = 32,
}
