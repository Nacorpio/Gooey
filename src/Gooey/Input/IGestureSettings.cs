namespace Gooey.Input;

/// <summary>The times and distances that decide whether pointer reports make a click, a double click, a long press or a drag.</summary>
/// <remarks>
/// <para>
/// A platform provides the values of the operating system through <see cref="Platform.IPlatform.Gestures"/>, and the
/// window puts them in its Environment, so an Element or an app replaces them by providing another
/// <see cref="IGestureSettings"/> there. A <see cref="GestureBehavior"/> reads them when a press or release arrives.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var options = new WindowOptions("App", new PixelSize(800, 600))
/// {
///     Environment = EnvironmentValues.Empty.With&lt;IGestureSettings&gt;(new GestureSettings { DragThreshold = 8f }),
/// };
/// </code>
/// </example>
public interface IGestureSettings
{
    /// <summary>Gets the longest time between two presses that make a double click.</summary>
    public TimeSpan DoubleClickTime { get; }

    /// <summary>Gets the farthest the second press of a double click may be from the first, in physical pixels.</summary>
    public float DoubleClickDistance { get; }

    /// <summary>Gets how far a pressed pointer must move to start a drag, in physical pixels.</summary>
    public float DragThreshold { get; }

    /// <summary>Gets how long a touch or pen must stay pressed and still to make a long press.</summary>
    public TimeSpan LongPressTime { get; }
}
