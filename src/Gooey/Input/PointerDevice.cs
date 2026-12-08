namespace Gooey.Input;

/// <summary>The kind of device a pointer Input Event comes from.</summary>
public enum PointerDevice : byte
{
    /// <summary>A mouse, trackpad or trackball, which can hover without pressing.</summary>
    Mouse,

    /// <summary>A finger on a touch screen, which has no hover and no buttons beyond its contact.</summary>
    Touch,

    /// <summary>A pen, which hovers near the screen and can have a barrel button and an eraser.</summary>
    Pen,
}
