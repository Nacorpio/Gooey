using Gooey.Input;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Platform.Windows;

/// <summary>The gesture thresholds of Windows, read each time they are asked for so a change in the Settings app applies at once.</summary>
/// <remarks>
/// <para>
/// The double click time is <c>GetDoubleClickTime</c>, and the double click distance is half of <c>SM_CXDOUBLECLK</c>,
/// which Windows gives as the width of the rectangle around the first click. The drag threshold is <c>SM_CXDRAG</c>.
/// A long press lasts as long as a double click, which is also the time Windows waits to show a context menu for touch.
/// </para>
/// </remarks>
internal sealed class Win32GestureSettings : IGestureSettings
{
    /// <inheritdoc/>
    public TimeSpan DoubleClickTime => TimeSpan.FromMilliseconds(GetDoubleClickTime());

    /// <inheritdoc/>
    public float DoubleClickDistance => Math.Max(GetSystemMetrics(SM.SM_CXDOUBLECLK), GetSystemMetrics(SM.SM_CYDOUBLECLK)) / 2f;

    /// <inheritdoc/>
    public float DragThreshold => Math.Max(GetSystemMetrics(SM.SM_CXDRAG), GetSystemMetrics(SM.SM_CYDRAG));

    /// <inheritdoc/>
    public TimeSpan LongPressTime => DoubleClickTime;
}
