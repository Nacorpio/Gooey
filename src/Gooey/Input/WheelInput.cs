using Gooey.Commands;

namespace Gooey.Input;

/// <summary>One report of a scroll wheel, a trackpad or a touch pan: where the pointer is and how far the user asks to scroll.</summary>
/// <remarks>
/// <para>
/// The distance is in physical pixels, so a platform converts wheel notches to pixels before it reports them, and an
/// Element scrolls by what it is given. A positive <see cref="DeltaY"/> asks to move the view down, toward the end of the
/// content, so the content moves up; a positive <see cref="DeltaX"/> asks to move the view toward the end of the flow.
/// </para>
/// </remarks>
/// <param name="Position">Where the pointer is, in physical pixels from the top-left corner of the client area. The event goes to the topmost Element there.</param>
/// <param name="DeltaX">How far to scroll along the flow, in physical pixels: positive toward the end of the flow.</param>
/// <param name="DeltaY">How far to scroll down, in physical pixels: positive toward the bottom of the content.</param>
/// <param name="Device">The kind of device: <see cref="PointerDevice.Mouse"/> for a wheel or trackpad, <see cref="PointerDevice.Touch"/> or <see cref="PointerDevice.Pen"/> for a pan.</param>
/// <param name="IsPrecise"><see langword="true"/> when the distances are exact pixels, as a trackpad or a touch pan gives, and <see langword="false"/> when they are whole wheel notches converted to pixels.</param>
/// <param name="Modifiers">The modifier keys that are down.</param>
/// <param name="Timestamp">The <see cref="System.Diagnostics.Stopwatch"/> timestamp at which the platform received the report, the clock of <see cref="Diagnostics.FrameRecord.PresentedTimestamp"/>.</param>
public readonly record struct WheelInput(
    Point Position,
    float DeltaX,
    float DeltaY,
    PointerDevice Device = PointerDevice.Mouse,
    bool IsPrecise = false,
    KeyModifiers Modifiers = KeyModifiers.None,
    long Timestamp = 0) : IInputCase<WheelInput>
{
    /// <inheritdoc/>
    public static bool TryGet(in InputEvent input, out WheelInput value) => input.TryGetValue(out value);
}
