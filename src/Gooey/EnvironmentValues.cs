using System.Diagnostics.CodeAnalysis;

namespace Gooey;

/// <summary>The values of an Environment: what Components read by type instead of receiving it through every layer (ADR-0018).</summary>
/// <remarks>
/// <para>
/// A set of values never changes. <see cref="With{T}"/> makes a new set that also holds one more value and leaves the
/// old one as it was, so a set can be kept and shared freely.
/// </para>
/// <para>
/// A value is found by exactly the type it was provided as, not by its other types: a value provided as
/// <c>IClock</c> is read as <c>IClock</c>, and not as the class that implements it. A set holds one value of a type;
/// providing another of the same type hides the earlier one.
/// </para>
/// <para>
/// An app provides values to a whole window through <see cref="WindowOptions.Environment"/>, and a Component provides
/// them to its subtree with <see cref="ComponentSetup.Provide{T}"/>. The nearest provider wins.
/// </para>
/// <para>
/// A value that changes over time is provided as a <see cref="Signal{T}"/>: the Environment keeps holding the same
/// Signal, and only the Elements that subscribe to it update when it is written. A Signal that other threads write
/// must be created while the UI thread has a <see cref="FrameQueue"/>, so create the queue before the window.
/// </para>
/// <para>
/// Reading allocates nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var environment = EnvironmentValues.Empty
///     .With&lt;IClock&gt;(new SystemClock())
///     .With(new Signal&lt;Palette&gt;(Palette.Light));
///
/// using var window = new Window(platform, gpu, new WindowOptions("Chat", new PixelSize(800, 600)) { Environment = environment });
///
/// static Element Time(ComponentSetup setup, Rect bounds)
/// {
///     var palette = setup.Environment.Get&lt;Signal&lt;Palette&gt;&gt;();
///     var clock = setup.Environment.Get&lt;IClock&gt;();
///
///     return setup.AddText(new Point(bounds.X, bounds.Y), clock.Now, new Font("Segoe UI", 14f), palette.Value.Text);
/// }
/// </code>
/// </example>
public sealed class EnvironmentValues
{
    /// <summary>The value provided last, linked to the ones before it, or <see langword="null"/> in an empty set.</summary>
    private readonly Entry? _newest;

    /// <summary>Creates a set that holds the values linked from an entry.</summary>
    /// <param name="newest">The value provided last, or <see langword="null"/> for no values.</param>
    private EnvironmentValues(Entry? newest) => _newest = newest;

    /// <summary>Gets the set that holds no values.</summary>
    public static EnvironmentValues Empty { get; } = new(null);

    /// <summary>Makes a set that holds the values of this one and one more.</summary>
    /// <typeparam name="T">The type the value is read by.</typeparam>
    /// <param name="value">The value. It hides an earlier value of <typeparamref name="T"/>.</param>
    /// <returns>The new set. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    public EnvironmentValues With<T>(T value)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(new Entry<T>(value, _newest));
    }

    /// <summary>Reads the value of a type.</summary>
    /// <typeparam name="T">The type the value was provided as.</typeparam>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The set holds no value of <typeparamref name="T"/>.</exception>
    public T Get<T>()
        where T : notnull
    {
        if (TryGet<T>(out var value))
            return value;

        throw new InvalidOperationException(
            $"The Environment holds no value of type '{typeof(T)}'. Provide one when the window is created, or from a Component above the one that reads it.");
    }

    /// <summary>Reads the value of a type, if there is one.</summary>
    /// <typeparam name="T">The type the value was provided as.</typeparam>
    /// <param name="value">The value, or the default of <typeparamref name="T"/> when there is none.</param>
    /// <returns><see langword="true"/> when the set holds a value of <typeparamref name="T"/>.</returns>
    public bool TryGet<T>([MaybeNullWhen(false)] out T value)
        where T : notnull
    {
        for (var entry = _newest; entry is not null; entry = entry.Older)
        {
            if (entry is Entry<T> found)
            {
                value = found.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    /// <summary>Makes a set that also holds a value, unless this one already holds a value of its type.</summary>
    /// <typeparam name="T">The type the value is read by.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>This set when it holds a value of <typeparamref name="T"/>; otherwise a new one.</returns>
    internal EnvironmentValues WithDefault<T>(T value)
        where T : notnull
        => TryGet<T>(out _) ? this : With(value);

    /// <summary>One value of a set, whatever its type.</summary>
    /// <param name="older">The value provided before this one.</param>
    private abstract class Entry(Entry? older)
    {
        /// <summary>Gets the value provided before this one, or <see langword="null"/> for the first.</summary>
        public Entry? Older { get; } = older;
    }

    /// <summary>A value, whose class names the type it is read by, so finding it needs no reflection and unboxes nothing.</summary>
    /// <typeparam name="T">The type the value is read by.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="older">The value provided before this one.</param>
    private sealed class Entry<T>(T value, Entry? older) : Entry(older)
    {
        /// <summary>Gets the value.</summary>
        public T Value { get; } = value;
    }
}
