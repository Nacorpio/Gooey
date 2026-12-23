using System.Text.Json;

namespace Gooey.Diagnostics;

/// <summary>A file a <see cref="FlightRecorder"/> saved, read back: the frames that led up to a missed frame, and the frames that missed.</summary>
/// <remarks>
/// <para>
/// A file is UTF-8 JSON with a <c>version</c> member. The version changes only when a member changes meaning or is
/// removed; a reader refuses a version it does not know, and a newer version of Gooey may add members that this
/// version ignores.
/// </para>
/// <para>
/// A frame holds <c>inputLatencyTicks</c>, the time from the oldest Input Event of the frame to its present, which is
/// <c>0</c> when the frame has no Input Event. A file saved before the member existed reads with no latency.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var recording = FlightRecording.Read(path);
/// foreach (var frame in recording.Frames.Where(static frame =&gt; frame.Missed))
///     Console.WriteLine($"{frame.Record.FrameNumber}: {frame.Record.UiTime.TotalMilliseconds} ms on the UI thread");
/// </code>
/// </example>
public sealed class FlightRecording
{
    /// <summary>The version of the format that <see cref="FlightRecorder"/> writes.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Creates a recording.</summary>
    /// <param name="savedAt">When the file was saved.</param>
    /// <param name="frameBudget">The budget the frames were judged against.</param>
    /// <param name="frames">The frames, oldest first.</param>
    public FlightRecording(DateTimeOffset savedAt, TimeSpan frameBudget, IReadOnlyList<FlightRecordedFrame> frames)
    {
        ArgumentNullException.ThrowIfNull(frames);

        SavedAt = savedAt;
        FrameBudget = frameBudget;
        Frames = frames;
    }

    /// <summary>Gets when the file was saved.</summary>
    public DateTimeOffset SavedAt { get; }

    /// <summary>Gets the time a frame may take on each thread, which decided which frames missed.</summary>
    public TimeSpan FrameBudget { get; }

    /// <summary>Gets the frames, oldest first.</summary>
    public IReadOnlyList<FlightRecordedFrame> Frames { get; }

    /// <summary>Reads a file that a <see cref="FlightRecorder"/> saved.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The recording.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="InvalidDataException">The file is not a recording, or has a version this reader does not know.</exception>
    public static FlightRecording Read(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        return Parse(File.ReadAllBytes(path));
    }

    /// <summary>Reads the content of a file that a <see cref="FlightRecorder"/> saved.</summary>
    /// <param name="utf8Json">The UTF-8 JSON.</param>
    /// <returns>The recording.</returns>
    /// <exception cref="InvalidDataException">The content is not a recording, or has a version this reader does not know.</exception>
    public static FlightRecording Parse(ReadOnlySpan<byte> utf8Json)
    {
        try
        {
            using var document = JsonDocument.Parse(utf8Json.ToArray());
            var root = document.RootElement;
            var version = root.GetProperty("version").GetInt32();
            if (version != CurrentVersion)
                throw new InvalidDataException($"The flight recording has version {version}, and this reader knows version {CurrentVersion}.");

            var frames = new List<FlightRecordedFrame>();
            foreach (var frame in root.GetProperty("frames").EnumerateArray())
                frames.Add(ReadFrame(frame));

            return new(
                root.GetProperty("savedAt").GetDateTimeOffset(),
                TimeSpan.FromTicks(root.GetProperty("frameBudgetTicks").GetInt64()),
                frames);
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("The content is not a flight recording.", exception);
        }
    }

    /// <summary>Reads one frame.</summary>
    /// <param name="frame">The JSON of the frame.</param>
    /// <returns>The frame.</returns>
    private static FlightRecordedFrame ReadFrame(JsonElement frame)
    {
        var pictures = frame.GetProperty("pictures");
        var glyphs = frame.GetProperty("glyphs");
        var record = new FrameRecord(
            frame.GetProperty("frameNumber").GetInt64(),
            TimeSpan.FromTicks(frame.GetProperty("uiTicks").GetInt64()),
            frame.GetProperty("uiAllocatedBytes").GetInt64(),
            TimeSpan.FromTicks(frame.GetProperty("renderTicks").GetInt64()),
            frame.GetProperty("renderAllocatedBytes").GetInt64(),
            frame.GetProperty("presentedTimestamp").GetInt64(),
            frame.GetProperty("shapedTextElements").GetInt32(),
            new(
                pictures.GetProperty("uploads").GetInt32(),
                pictures.GetProperty("uploadedBytes").GetInt64(),
                pictures.GetProperty("textures").GetInt32(),
                pictures.GetProperty("textureBytes").GetInt64(),
                pictures.GetProperty("stagingBytes").GetInt64()),
            new(
                glyphs.GetProperty("rasterized").GetInt32(),
                glyphs.GetProperty("evicted").GetInt32(),
                glyphs.GetProperty("uploadedBytes").GetInt64(),
                glyphs.GetProperty("extraPasses").GetInt32(),
                glyphs.GetProperty("pages").GetInt32(),
                glyphs.GetProperty("textureBytes").GetInt64(),
                glyphs.GetProperty("stagingBytes").GetInt64()),
            frame.TryGetProperty("inputLatencyTicks", out var latency) ? TimeSpan.FromTicks(latency.GetInt64()) : TimeSpan.Zero);

        return new(record, frame.GetProperty("missed").GetBoolean());
    }
}

/// <summary>One frame of a <see cref="FlightRecording"/>.</summary>
/// <param name="Record">What the frame cost.</param>
/// <param name="Missed"><see langword="true"/> when the frame took longer than the budget on the UI thread or on the render thread.</param>
public readonly record struct FlightRecordedFrame(FrameRecord Record, bool Missed);
