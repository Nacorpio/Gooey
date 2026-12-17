using Gooey.Commands;

namespace Gooey.Input;

/// <summary>A gesture that a <see cref="GestureBehavior"/> recognized from pointer reports.</summary>
/// <param name="Kind">The gesture.</param>
/// <param name="Position">Where the pointer is, in physical pixels from the top-left corner of the client area.</param>
/// <param name="Origin">Where the pointer was pressed, in the same coordinates.</param>
/// <param name="Delta">How far the pointer moved since the last report of the gesture, or since <paramref name="Origin"/> for <see cref="GestureKind.DragStart"/>, in physical pixels.</param>
/// <param name="Device">The kind of device.</param>
/// <param name="Button">The button that was pressed.</param>
/// <param name="Modifiers">The modifier keys that were down at the press.</param>
/// <param name="ClickCount">The number of clicks in a row, <c>1</c> for a click and <c>2</c> for a double click, and <c>0</c> for the other gestures. The default is <c>0</c>.</param>
public readonly record struct GestureInput(
    GestureKind Kind,
    Point Position,
    Point Origin,
    Point Delta,
    PointerDevice Device,
    PointerButtons Button,
    KeyModifiers Modifiers,
    int ClickCount = 0);
