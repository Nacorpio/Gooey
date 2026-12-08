namespace Gooey;

/// <summary>How a new window looks when it opens.</summary>
/// <param name="Title">The title the operating system shows for the window.</param>
/// <param name="Size">The size of the client area, in physical pixels.</param>
public sealed record WindowOptions(string Title, PixelSize Size)
{
    /// <summary>Gets the values the app provides to every Component in the window. The default is <see cref="EnvironmentValues.Empty"/>.</summary>
    /// <remarks>
    /// <para>
    /// The window adds its own services, and a value provided here replaces a service of the same type; see
    /// <see cref="Window.Environment"/>.
    /// </para>
    /// </remarks>
    public EnvironmentValues Environment { get; init; } = EnvironmentValues.Empty;

    /// <summary>Gets how the window saves the frames that led up to a missed frame, or <see langword="null"/> for a window that saves none. The default is <see langword="null"/>.</summary>
    public Diagnostics.FlightRecorderOptions? FlightRecorder { get; init; }
}
