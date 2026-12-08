using Gooey.Commands;

namespace Gooey.Input;

/// <summary>One report of a pointer: where it is, which device it is, and which buttons and modifier keys are down.</summary>
/// <param name="Kind">What the report says.</param>
/// <param name="Position">Where the pointer is, in physical pixels from the top-left corner of the client area. It is the last known place for <see cref="PointerEventKind.Leave"/> and <see cref="PointerEventKind.Cancel"/>.</param>
/// <param name="Device">The kind of device.</param>
/// <param name="PointerId">The identifier of the pointer, which stays the same from first contact to last: one for a mouse, one for each finger.</param>
/// <param name="Button">The button that changed, for <see cref="PointerEventKind.Press"/> and <see cref="PointerEventKind.Release"/>, and <see cref="PointerButtons.None"/> otherwise.</param>
/// <param name="Buttons">The buttons that are down after this report.</param>
/// <param name="Modifiers">The modifier keys that are down.</param>
/// <param name="Timestamp">The <see cref="System.Diagnostics.Stopwatch"/> timestamp at which the platform received the report, the clock of <see cref="Diagnostics.FrameRecord.PresentedTimestamp"/>.</param>
public readonly record struct PointerInput(
    PointerEventKind Kind,
    Point Position,
    PointerDevice Device = PointerDevice.Mouse,
    int PointerId = 0,
    PointerButtons Button = PointerButtons.None,
    PointerButtons Buttons = PointerButtons.None,
    KeyModifiers Modifiers = KeyModifiers.None,
    long Timestamp = 0) : IInputCase<PointerInput>
{
    /// <inheritdoc/>
    public static bool TryGet(in InputEvent input, out PointerInput value) => input.TryGetValue(out value);
}
