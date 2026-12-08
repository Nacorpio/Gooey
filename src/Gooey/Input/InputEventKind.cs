namespace Gooey.Input;

/// <summary>The case an <see cref="InputEvent"/> holds.</summary>
public enum InputEventKind : byte
{
    /// <summary>The Input Event holds nothing, as a default value does.</summary>
    None,

    /// <summary>The Input Event is a <see cref="PointerInput"/>.</summary>
    Pointer,

    /// <summary>The Input Event is a <see cref="WheelInput"/>.</summary>
    Wheel,

    /// <summary>The Input Event is a <see cref="KeyInput"/>.</summary>
    Key,
}
