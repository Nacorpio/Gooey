using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Gooey;

/// <summary>A preallocated ring buffer that records the Invalidation Causes of one thread while it is open.</summary>
/// <remarks>
/// <para>A log records the writes that change a Signal on the thread that started it, in the order they happen. Start it on the UI thread: writes queued from other threads are applied there when the <see cref="FrameQueue"/> is drained, so the log records them at that moment, and it never sees the writes other threads apply to their own state. When a log is full, each new cause replaces the oldest one.</para>
/// <para>While no log is open on any thread, recording costs one branch per write. Recording allocates nothing either way, because a log allocates its buffer when it starts.</para>
/// <para>A cause holds the Signal's <see cref="Signal{T}.Id"/> and the reason, never the written value.</para>
/// <para>The causes can be read, and the log disposed, from any thread.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var log = InvalidationCauseLog.Start(1024);
///
/// unread.Value = 3;
///
/// foreach (var cause in log.ToArray())
///     Console.WriteLine($"Signal {cause.SignalId}: {cause.Reason}");
/// </code>
/// </example>
public sealed class InvalidationCauseLog : IDisposable
{
    /// <summary>Guards the lists of open logs of every thread, and <see cref="_openCount"/>.</summary>
    private static readonly Lock _registryGate = new();

    /// <summary>The open logs of the calling thread, or <see langword="null"/> if it has never started one.</summary>
    [ThreadStatic]
    private static OpenLogs? _threadLogs;

    /// <summary>The number of open logs on all threads.</summary>
    private static int _openCount;

    /// <summary>The sequence number of the last recorded cause, shared by all logs.</summary>
    private static long _sequence;

    /// <summary>Guards the buffer and <see cref="_recorded"/>.</summary>
    private readonly Lock _gate = new();

    /// <summary>The ring buffer of causes.</summary>
    private readonly InvalidationCause[] _causes;

    /// <summary>The open logs of the thread that started this log.</summary>
    private readonly OpenLogs _owner;

    /// <summary>The number of causes recorded since the log started.</summary>
    private long _recorded;

    /// <summary>Creates a log with an empty buffer.</summary>
    /// <param name="capacity">The number of causes the buffer holds.</param>
    /// <param name="owner">The open logs of the thread that starts the log.</param>
    private InvalidationCauseLog(int capacity, OpenLogs owner)
    {
        _causes = new InvalidationCause[capacity];
        _owner = owner;
    }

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

        var owner = _threadLogs ??= new();
        var log = new InvalidationCauseLog(capacity, owner);
        lock (_registryGate)
        {
            owner.Logs = [.. owner.Logs, log];
            _openCount++;
        }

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
            var logs = _owner.Logs;
            var index = Array.IndexOf(logs, this);
            if (index < 0)
                return;

            _owner.Logs = [.. logs.AsSpan(0, index), .. logs.AsSpan(index + 1)];
            _openCount--;
        }
    }

    /// <summary>Records that a write changed a Signal, if any log is open.</summary>
    /// <param name="signalId">The <see cref="Signal{T}.Id"/> of the Signal.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void RecordSignalWrite(long signalId)
    {
        if (_openCount != 0)
            Record(signalId, InvalidationReason.SignalWrite);
    }

    /// <summary>Records a cause in every log the calling thread has open.</summary>
    /// <param name="signalId">The <see cref="Signal{T}.Id"/> of the Signal.</param>
    /// <param name="reason">Why the Signal changed.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Record(long signalId, InvalidationReason reason)
    {
        var logs = _threadLogs?.Logs;
        if (logs is null || logs.Length == 0)
            return;

        var cause = new InvalidationCause(Interlocked.Increment(ref _sequence), Stopwatch.GetTimestamp(), signalId, reason);
        foreach (var log in logs)
        {
            lock (log._gate)
            {
                log._causes[log._recorded % log._causes.Length] = cause;
                log._recorded++;
            }
        }
    }

    /// <summary>The logs one thread has open, replaced as a whole when one starts or is disposed.</summary>
    private sealed class OpenLogs
    {
        /// <summary>Gets or sets the open logs, in the order they started. The default is empty.</summary>
        public InvalidationCauseLog[] Logs { get; set; } = [];
    }
}
