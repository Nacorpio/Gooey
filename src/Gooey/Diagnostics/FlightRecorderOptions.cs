namespace Gooey.Diagnostics;

/// <summary>How a <see cref="FlightRecorder"/> decides that a frame missed its budget, and where and how much it saves.</summary>
/// <param name="Folder">The folder the recorder saves files in. It is created when the first file is saved.</param>
/// <example>
/// <code language="csharp">
/// var options = new WindowOptions("Chat", new PixelSize(800, 600))
/// {
///     FlightRecorder = new FlightRecorderOptions(Path.Combine(Path.GetTempPath(), "chat-flight")) { Duration = TimeSpan.FromSeconds(10) },
/// };
/// </code>
/// </example>
public sealed record FlightRecorderOptions(string Folder)
{
    /// <summary>Gets how far back from the first missed frame of a burst a file reaches. The default is 5 seconds.</summary>
    /// <remarks>A file never holds more frames than the <see cref="FrameTimeline.Capacity"/> of the timeline.</remarks>
    public TimeSpan Duration { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>Gets the time a frame may take on the UI thread and on the render thread. A frame that takes longer on either misses its budget. The default is 1/60 of a second.</summary>
    public TimeSpan FrameBudget { get; init; } = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    /// <summary>Gets how long the recorder waits after a missed frame before it saves, so that the misses of one burst go into one file. The default is 500 milliseconds.</summary>
    public TimeSpan Settle { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>Gets the number of files the folder keeps. When a new file is saved the oldest ones beyond this number are deleted. The default is 10.</summary>
    public int MaxFiles { get; init; } = 10;
}
