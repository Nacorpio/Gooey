using System.Diagnostics;
using System.Text.Json;

namespace Gooey.Diagnostics;

/// <summary>Watches a <see cref="FrameTimeline"/> and, when a frame misses its budget, saves the frames that led up to it to a file (ADR-0011).</summary>
/// <remarks>
/// <para>
/// The timeline already keeps the recent frames in a preallocated ring, so keeping them costs nothing more. Checking a
/// frame allocates nothing and takes no more than a comparison and a lock held for a few instructions. The file is
/// written on a thread of its own, so a save never delays a frame.
/// </para>
/// <para>
/// A frame misses its budget when it took longer than <see cref="FlightRecorderOptions.FrameBudget"/> on the UI
/// thread or on the render thread. Misses that follow each other within <see cref="FlightRecorderOptions.Settle"/>
/// are one burst and one file. The folder keeps at most <see cref="FlightRecorderOptions.MaxFiles"/> files, and the
/// oldest are deleted first. A miss that is still waiting to be saved when the recorder is disposed is saved first.
/// </para>
/// <para>
/// Read a file with <see cref="FlightRecording.Read(string)"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var recorder = new FlightRecorder(window.Timeline, new FlightRecorderOptions(folder));
/// recorder.Saved += static path =&gt; Console.WriteLine($"Saved {path}");
/// </code>
/// </example>
public sealed class FlightRecorder : IDisposable
{
    /// <summary>The timeline that is watched.</summary>
    private readonly FrameTimeline _timeline;

    /// <summary>The options.</summary>
    private readonly FlightRecorderOptions _options;

    /// <summary>Guards the burst that waits to be saved.</summary>
    private readonly Lock _gate = new();

    /// <summary>Wakes the writer thread when a frame missed, and when the recorder is disposed.</summary>
    private readonly SemaphoreSlim _wake = new(0);

    /// <summary>Ends the wait of the writer thread when the recorder is disposed.</summary>
    private readonly ManualResetEventSlim _disposed = new(false);

    /// <summary>The thread that writes files.</summary>
    private readonly Thread _writer;

    /// <summary>The frame number of the first miss of the waiting burst, or <c>-1</c>.</summary>
    private long _firstMiss = -1;

    /// <summary>The timestamp at which the first frame of the waiting burst was presented.</summary>
    private long _firstMissTimestamp;

    /// <summary>Whether the writer thread was woken for the waiting burst.</summary>
    private bool _signaled;

    /// <summary>The number of files saved, which keeps names unique.</summary>
    private int _saveCount;

    /// <summary>Creates a recorder that watches a timeline and starts its writer thread.</summary>
    /// <param name="timeline">The timeline to watch. A timeline has one recorder.</param>
    /// <param name="options">Where to save, and what counts as a missed frame.</param>
    /// <exception cref="ArgumentNullException"><paramref name="timeline"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The folder is empty, <see cref="FlightRecorderOptions.Duration"/> or <see cref="FlightRecorderOptions.FrameBudget"/> is not above zero, <see cref="FlightRecorderOptions.Settle"/> is negative, or <see cref="FlightRecorderOptions.MaxFiles"/> is less than <c>1</c>.</exception>
    /// <exception cref="InvalidOperationException">The timeline already has a recorder.</exception>
    public FlightRecorder(FrameTimeline timeline, FlightRecorderOptions options)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrEmpty(options.Folder);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(options.Duration, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(options.FrameBudget, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.Settle, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxFiles, 1);

        _timeline = timeline;
        _options = options;
        _writer = new Thread(Write) { IsBackground = true, Name = "Gooey flight recorder" };
        timeline.Attach(this);
        _writer.Start();
    }

    /// <summary>Occurs, on the writer thread, after a file was saved.</summary>
    /// <remarks>The handler receives the path of the file.</remarks>
    public event Action<string>? Saved;

    /// <summary>Gets the exception of the last save that failed, such as a folder that cannot be written, or <see langword="null"/>.</summary>
    public Exception? LastError { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed.IsSet)
            return;

        _timeline.Detach(this);
        _disposed.Set();
        _wake.Release();
        _writer.Join();
    }

    /// <summary>Checks a frame that was just presented.</summary>
    /// <param name="record">What the frame cost.</param>
    internal void OnFrame(in FrameRecord record)
    {
        if (record.UiTime <= _options.FrameBudget && record.RenderTime <= _options.FrameBudget)
            return;

        lock (_gate)
        {
            if (_firstMiss < 0)
            {
                _firstMiss = record.FrameNumber;
                _firstMissTimestamp = record.PresentedTimestamp;
            }

            if (_signaled)
                return;

            _signaled = true;
        }

        _wake.Release();
    }

    /// <summary>Waits for a miss, lets its burst settle, and saves it, until the recorder is disposed.</summary>
    private void Write()
    {
        while (true)
        {
            _wake.Wait();

            if (!_disposed.IsSet)
                _disposed.Wait(_options.Settle);

            long first;
            long firstTimestamp;
            lock (_gate)
            {
                first = _firstMiss;
                firstTimestamp = _firstMissTimestamp;
                _firstMiss = -1;
                _signaled = false;
            }

            if (first >= 0)
                Save(firstTimestamp);

            if (_disposed.IsSet)
                return;
        }
    }

    /// <summary>Saves the frames from the duration before the first miss of a burst up to the latest frame.</summary>
    /// <param name="firstMissTimestamp">The timestamp at which the first missed frame was presented.</param>
    private void Save(long firstMissTimestamp)
    {
        try
        {
            var frames = new FrameRecord[_timeline.Capacity];
            var count = _timeline.CopyRecent(frames);
            var from = firstMissTimestamp - (long)(_options.Duration.TotalSeconds * Stopwatch.Frequency);

            Directory.CreateDirectory(_options.Folder);
            var name = $"flight-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss-fff}-{Interlocked.Increment(ref _saveCount):D4}.json";
            var path = Path.Combine(_options.Folder, name);
            using (var stream = File.Create(path))
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                WriteRecording(writer, frames.AsSpan(0, count), from);

            Prune();
            Saved?.Invoke(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LastError = exception;
        }
    }

    /// <summary>Writes the JSON of a recording.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="frames">The frames the timeline holds, oldest first.</param>
    /// <param name="from">The earliest timestamp to include.</param>
    private void WriteRecording(Utf8JsonWriter writer, ReadOnlySpan<FrameRecord> frames, long from)
    {
        writer.WriteStartObject();
        writer.WriteNumber("version", FlightRecording.CurrentVersion);
        writer.WriteString("savedAt", DateTimeOffset.UtcNow);
        writer.WriteNumber("frameBudgetTicks", _options.FrameBudget.Ticks);
        writer.WriteStartArray("frames");
        foreach (var frame in frames)
        {
            if (frame.PresentedTimestamp < from)
                continue;

            writer.WriteStartObject();
            writer.WriteNumber("frameNumber", frame.FrameNumber);
            writer.WriteBoolean("missed", frame.UiTime > _options.FrameBudget || frame.RenderTime > _options.FrameBudget);
            writer.WriteNumber("uiTicks", frame.UiTime.Ticks);
            writer.WriteNumber("uiAllocatedBytes", frame.UiAllocatedBytes);
            writer.WriteNumber("renderTicks", frame.RenderTime.Ticks);
            writer.WriteNumber("renderAllocatedBytes", frame.RenderAllocatedBytes);
            writer.WriteNumber("presentedTimestamp", frame.PresentedTimestamp);
            writer.WriteNumber("shapedTextElements", frame.ShapedTextElements);
            writer.WriteNumber("inputLatencyTicks", frame.InputLatency.Ticks);
            writer.WriteStartObject("pictures");
            writer.WriteNumber("uploads", frame.Pictures.Uploads);
            writer.WriteNumber("uploadedBytes", frame.Pictures.UploadedBytes);
            writer.WriteNumber("textures", frame.Pictures.Textures);
            writer.WriteNumber("textureBytes", frame.Pictures.TextureBytes);
            writer.WriteNumber("stagingBytes", frame.Pictures.StagingBytes);
            writer.WriteEndObject();
            writer.WriteStartObject("glyphs");
            writer.WriteNumber("rasterized", frame.Glyphs.Rasterized);
            writer.WriteNumber("evicted", frame.Glyphs.Evicted);
            writer.WriteNumber("uploadedBytes", frame.Glyphs.UploadedBytes);
            writer.WriteNumber("extraPasses", frame.Glyphs.ExtraPasses);
            writer.WriteNumber("pages", frame.Glyphs.Pages);
            writer.WriteNumber("textureBytes", frame.Glyphs.TextureBytes);
            writer.WriteNumber("stagingBytes", frame.Glyphs.StagingBytes);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>Deletes the oldest files beyond <see cref="FlightRecorderOptions.MaxFiles"/>.</summary>
    private void Prune()
    {
        var files = Directory.GetFiles(_options.Folder, "flight-*.json");
        Array.Sort(files, StringComparer.Ordinal);

        for (var i = 0; i < files.Length - _options.MaxFiles; i++)
            File.Delete(files[i]);
    }
}
