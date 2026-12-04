using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Gooey;

/// <summary>A preallocated ring buffer that records the Invalidation Causes of one thread while it is open.</summary>
/// <remarks>
/// <para>A log records the writes that change a Signal, and the changes to windows and their Elements, made on the thread that started it, in the order they happen. Start it on the UI thread: writes queued from other threads are applied there when the <see cref="FrameQueue"/> is drained, so the log records them at that moment, and it never sees the writes other threads apply to their own state. When a log is full, each new cause replaces the oldest one.</para>
/// <para>While no log is open on any thread, recording costs one branch per change. Recording allocates nothing either way, because a log allocates its buffer when it starts.</para>
/// <para>A cause holds the Signal's <see cref="Signal{T}.Id"/>, or the window and the Element concerned, and the reason, never a written value.</para>
/// <para>The causes can be read, and the log disposed, from any thread.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var log = InvalidationCauseLog.Start(1024);
///
/// unread.Value = 3;
///
/// foreach (var cause in log.ToArray())
///     Console.WriteLine($"{cause.Reason}: Signal {cause.SignalId}, Element {cause.Element}");
/// </code>
/// </example>
public sealed class InvalidationCauseLog : IDisposable
{
    /// <summary>Guards <see cref="_open"/> while a log starts or is disposed.</summary>
    private static readonly Lock _registryGate = new();

    /// <summary>The logs that are open on all threads, replaced as a whole when one starts or is disposed.</summary>
    private static InvalidationCauseLog[] _open = [];

    /// <summary>The sequence number of the last recorded cause, shared by all logs.</summary>
    private static long _sequence;

    /// <summary>Guards the buffer and <see cref="_recorded"/>.</summary>
    private readonly Lock _gate = new();

    /// <summary>The ring buffer of causes.</summary>
    private readonly InvalidationCause[] _causes;

    /// <summary>The managed ID of the thread whose writes the log records.</summary>
    private readonly int _threadId = Environment.CurrentManagedThreadId;

    /// <summary>The number of causes recorded since the log started.</summary>
    private long _recorded;

    /// <summary>Creates a log with an empty buffer, for the calling thread.</summary>
    /// <param name="capacity">The number of causes the buffer holds.</param>
    private InvalidationCauseLog(int capacity) => _causes = new InvalidationCause[capacity];

    /// <summary>Gets the number of causes the log holds before it replaces the oldest.</summary>
    public int Capacity => _causes.Length;

    /// <summary>Gets the number of causes recorded since the log started, including those since replaced.</summary>
    public long TotalRecorded
    {
        get
        {
            lock (_gate)
                return _recorded;
        }
    }

    /// <summary>Starts recording the Invalidation Causes of the calling thread into a new log.</summary>
    /// <param name="capacity">The number of causes the log holds before it replaces the oldest.</param>
    /// <returns>The open log, which stops recording when disposed.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is zero or negative.</exception>
    public static InvalidationCauseLog Start(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        var log = new InvalidationCauseLog(capacity);
        lock (_registryGate)
            _open = [.. _open, log];

        return log;
    }

    /// <summary>Copies the causes the log holds.</summary>
    /// <returns>The causes, oldest first.</returns>
    public InvalidationCause[] ToArray()
    {
        lock (_gate)
        {
            var count = (int)Math.Min(_recorded, _causes.Length);
            var start = (int)((_recorded - count) % _causes.Length);
            var result = new InvalidationCause[count];
            for (var i = 0; i < count; i++)
                result[i] = _causes[(start + i) % _causes.Length];

            return result;
        }
    }

    /// <summary>Stops recording. The causes recorded so far stay readable.</summary>
    public void Dispose()
    {
        lock (_registryGate)
        {
            var index = Array.IndexOf(_open, this);
            if (index >= 0)
                _open = [.. _open.AsSpan(0, index), .. _open.AsSpan(index + 1)];
        }
    }

    /// <summary>Records that a write changed a Signal, if any log is open.</summary>
    /// <param name="signalId">The <see cref="Signal{T}.Id"/> of the Signal.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void RecordSignalWrite(long signalId)
    {
        if (_open.Length != 0)
            Record(signalId, InvalidationReason.SignalWrite, 0, default);
    }

    /// <summary>Records a change to a window or one of its Elements, if any log is open.</summary>
    /// <param name="windowId">The <see cref="Window.Id"/> of the window.</param>
    /// <param name="element">The Element, or <see cref="ElementId.Root"/> for the window itself.</param>
    /// <param name="reason">What happened.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void RecordElement(long windowId, ElementId element, InvalidationReason reason)
    {
        if (_open.Length != 0)
            Record(0, reason, windowId, element);
    }

    /// <summary>Records a cause in every log the calling thread has open.</summary>
    /// <param name="signalId">The <see cref="Signal{T}.Id"/> of the Signal, or <c>0</c>.</param>
    /// <param name="reason">What happened.</param>
    /// <param name="windowId">The <see cref="Window.Id"/> of the window concerned, or <c>0</c>.</param>
    /// <param name="element">The Element concerned.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Record(long signalId, InvalidationReason reason, long windowId, ElementId element)
    {
        // A thread-static list of logs would allocate the first time each writing thread touches it, so the open logs are filtered by thread instead.
        var threadId = Environment.CurrentManagedThreadId;
        InvalidationCause? cause = null;
        foreach (var log in _open)
        {
            if (log._threadId != threadId)
                continue;

            cause ??= new(Interlocked.Increment(ref _sequence), Stopwatch.GetTimestamp(), signalId, reason, windowId, element);
            lock (log._gate)
            {
                log._causes[log._recorded % log._causes.Length] = cause.Value;
                log._recorded++;
            }
        }
    }
}
