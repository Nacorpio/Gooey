namespace Gooey.Diagnostics;

/// <summary>The record of a window's recent frames: how many it presented, and what each cost on each thread (ADR-0011).</summary>
/// <remarks>
/// <para>
/// The timeline keeps the last <see cref="Capacity"/> frames in a preallocated ring buffer, so recording a frame
/// allocates nothing. It may be read from any thread.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// Span&lt;FrameRecord&gt; frames = stackalloc FrameRecord[16];
/// var count = window.Timeline.CopyRecent(frames);
/// </code>
/// </example>
public sealed class FrameTimeline
{
    /// <summary>The number of frames a timeline keeps unless told otherwise.</summary>
    public const int DefaultCapacity = 512;

    /// <summary>Guards the ring buffer and the counter.</summary>
    private readonly Lock _gate = new();

    /// <summary>The ring buffer of recent frames.</summary>
    private readonly FrameRecord[] _records;

    /// <summary>The number of frames presented since the window opened.</summary>
    private long _framesPresented;

    /// <summary>The recorder that watches the timeline, or <see langword="null"/>.</summary>
    private volatile FlightRecorder? _recorder;

    /// <summary>Creates an empty timeline that keeps the given number of recent frames.</summary>
    /// <param name="capacity">The number of recent frames to keep.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is less than <c>1</c>.</exception>
    public FrameTimeline(int capacity = DefaultCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);

        _records = new FrameRecord[capacity];
    }

    /// <summary>Gets the number of recent frames the timeline keeps.</summary>
    public int Capacity => _records.Length;

    /// <summary>Gets the number of frames presented since the window opened.</summary>
    public long FramesPresented
    {
        get
        {
            lock (_gate)
                return _framesPresented;
        }
    }

    /// <summary>Gets the most recent frame.</summary>
    /// <param name="record">The most recent frame, or the default value when no frame was presented.</param>
    /// <returns><see langword="true"/> when at least one frame was presented.</returns>
    public bool TryGetLatest(out FrameRecord record)
    {
        lock (_gate)
        {
            if (_framesPresented == 0)
            {
                record = default;

                return false;
            }

            record = _records[(int)((_framesPresented - 1) % _records.Length)];

            return true;
        }
    }

    /// <summary>Copies the most recent frames, oldest first.</summary>
    /// <param name="destination">The span to copy into; at most its length of frames is copied.</param>
    /// <returns>The number of frames copied.</returns>
    public int CopyRecent(Span<FrameRecord> destination)
    {
        lock (_gate)
        {
            var count = (int)Math.Min(Math.Min(_framesPresented, _records.Length), destination.Length);
            var first = _framesPresented - count;

            for (var i = 0; i < count; i++)
                destination[i] = _records[(int)((first + i) % _records.Length)];

            return count;
        }
    }

    /// <summary>Records a presented frame.</summary>
    /// <param name="record">What the frame cost.</param>
    internal void Add(in FrameRecord record)
    {
        lock (_gate)
        {
            _records[(int)(_framesPresented % _records.Length)] = record;
            _framesPresented++;
        }

        _recorder?.OnFrame(record);
    }

    /// <summary>Makes a recorder watch the timeline.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <exception cref="InvalidOperationException">The timeline already has a recorder.</exception>
    internal void Attach(FlightRecorder recorder)
    {
        if (Interlocked.CompareExchange(ref _recorder, recorder, null) is not null)
            throw new InvalidOperationException("The timeline already has a Flight Recorder.");
    }

    /// <summary>Stops a recorder from watching the timeline.</summary>
    /// <param name="recorder">The recorder.</param>
    internal void Detach(FlightRecorder recorder) => Interlocked.CompareExchange(ref _recorder, null, recorder);
}
