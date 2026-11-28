using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Gooey;

/// <summary>A preallocated ring buffer that records Invalidation Causes while it is open.</summary>
/// <remarks>
/// <para>Every write that changes a Signal is recorded in every open log, in the order the writes happen. When a log is full, each new cause replaces the oldest one.</para>
/// <para>While no log is open, recording costs one branch per write. Recording allocates nothing either way, because a log allocates its buffer when it starts.</para>
/// <para>A cause holds the Signal's <see cref="Signal{T}.Id"/> and the reason, never the written value.</para>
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
    /// <summary>Guards the open logs, their buffers and the sequence number.</summary>
    private static readonly Lock _gate = new();

    /// <summary>The logs that are open, replaced as a whole when one starts or is disposed.</summary>
    private static InvalidationCauseLog[] _open = [];

    /// <summary>The sequence number of the last recorded cause.</summary>
    private static long _sequence;

    /// <summary>The ring buffer of causes.</summary>
    private readonly InvalidationCause[] _causes;

    /// <summary>The number of causes recorded since the log started.</summary>
    private long _recorded;

    /// <summary>Creates a log with an empty buffer.</summary>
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

    /// <summary>Starts recording Invalidation Causes into a new log.</summary>
    /// <param name="capacity">The number of causes the log holds before it replaces the oldest.</param>
    /// <returns>The open log, which stops recording when disposed.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is zero or negative.</exception>
    public static InvalidationCauseLog Start(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        var log = new InvalidationCauseLog(capacity);
        lock (_gate)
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
        lock (_gate)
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
            Record(signalId, InvalidationReason.SignalWrite);
    }

    /// <summary>Records a cause in every open log.</summary>
    /// <param name="signalId">The <see cref="Signal{T}.Id"/> of the Signal.</param>
    /// <param name="reason">Why the Signal changed.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Record(long signalId, InvalidationReason reason)
    {
        var timestamp = Stopwatch.GetTimestamp();

        lock (_gate)
        {
            var cause = new InvalidationCause(++_sequence, timestamp, signalId, reason);
            foreach (var log in _open)
            {
                log._causes[log._recorded % log._causes.Length] = cause;
                log._recorded++;
            }
        }
    }
}
