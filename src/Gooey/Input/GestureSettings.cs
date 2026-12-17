namespace Gooey.Input;

/// <summary>Fixed <see cref="IGestureSettings"/>, which a headless platform and an app that sets its own values use.</summary>
/// <example>
/// <code language="csharp">
/// var settings = new GestureSettings { DoubleClickTime = TimeSpan.FromMilliseconds(300) };
/// </code>
/// </example>
public sealed record GestureSettings : IGestureSettings
{
    /// <summary>Gets the settings with the default of each value.</summary>
    public static GestureSettings Default { get; } = new();

    /// <summary>Gets or sets the longest time between two presses that make a double click. The default is 500 milliseconds.</summary>
    public TimeSpan DoubleClickTime { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>Gets or sets the farthest the second press of a double click may be from the first, in physical pixels. The default is <c>4</c>.</summary>
    public float DoubleClickDistance { get; init; } = 4f;

    /// <summary>Gets or sets how far a pressed pointer must move to start a drag, in physical pixels. The default is <c>4</c>.</summary>
    public float DragThreshold { get; init; } = 4f;

    /// <summary>Gets or sets how long a touch or pen must stay pressed and still to make a long press. The default is 500 milliseconds.</summary>
    public TimeSpan LongPressTime { get; init; } = TimeSpan.FromMilliseconds(500);
}
