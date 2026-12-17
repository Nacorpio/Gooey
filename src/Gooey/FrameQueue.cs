using System.Runtime.ExceptionServices;

namespace Gooey;

/// <summary>Holds the Signal writes made from other threads until the UI thread reaches a frame boundary.</summary>
/// <remarks>
/// <para>A Frame Queue belongs to the thread that creates it, its UI thread. A Signal created on that thread writes directly when written on the UI thread, and queues the write here when written on any other thread. <see cref="Drain"/> applies the queued writes on the UI thread, at a frame boundary, so no write lands in the middle of a frame.</para>
/// <para>Several writes to the same Signal before a drain are combined: the Signal keeps its place in the queue from its first write, takes the value of its last write, and notifies its subscribers once.</para>
/// <para>A Signal created on a thread without a Frame Queue writes directly on every thread. Create the Frame Queue on the UI thread before the Signals the UI reads.</para>
/// <para>A queued write that throws, for example from a subscriber, does not stop the writes after it. <see cref="Drain"/> applies them all, then throws.</para>
/// <para>Queueing and draining allocate nothing once the queue has grown to the number of Signals written between two drains, unless a write throws.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var frames = new FrameQueue();
/// var reply = new Signal&lt;string&gt;("");
///
/// _ = Task.Run(async () =&gt;
/// {
///     var text = new StringBuilder();
///     await foreach (var token in model.StreamAsync(prompt))
///         reply.Value = text.Append(token).ToString();
/// });
///
/// // At each frame boundary, on the UI thread:
/// frames.Drain();
/// </code>
/// </example>
public sealed class FrameQueue : IDisposable
{
    /// <summary>The number of writes the queue holds before it first grows.</summary>
    private const int InitialCapacity = 16;

    /// <summary>The Frame Queue of the calling thread, or <see langword="null"/> if it has none.</summary>
    [ThreadStatic]
    private static FrameQueue? _current;

    /// <summary>The managed ID of the UI thread.</summary>
    private readonly int _uiThreadId = Environment.CurrentManagedThreadId;

    /// <summary>The Frame Queue the UI thread had before this one, restored on <see cref="Dispose"/>.</summary>
    private readonly FrameQueue? _previous;

    /// <summary>The writes queued since the last drain, in the order of each Signal's first write.</summary>
    private IQueuedWrite[] _queued = new IQueuedWrite[InitialCapacity];

    /// <summary>The buffer the current or last drain applied, reused as <see cref="_queued"/> by the next drain.</summary>
    private IQueuedWrite[] _draining = new IQueuedWrite[InitialCapacity];

    /// <summary>The number of writes in <see cref="_queued"/>.</summary>
    private int _queuedCount;

    /// <summary>Whether <see cref="Drain"/> is running.</summary>
    private bool _isDraining;

    /// <summary>Creates a Frame Queue with no writes, whose UI thread is the calling thread.</summary>
    /// <remarks>Signals created on the calling thread from now on queue their writes from other threads here.</remarks>
    public FrameQueue()
    {
        _previous = _current;
        _current = this;
    }

    /// <summary>Gets the Frame Queue of the calling thread, or <see langword="null"/> if the thread has none.</summary>
    public static FrameQueue? Current => _current;

    /// <summary>Gets a value indicating whether the calling thread is the UI thread of this queue.</summary>
    public bool IsOnUiThread => Environment.CurrentManagedThreadId == _uiThreadId;

    /// <summary>Raised on the writing thread, while it holds <see cref="Gate"/>, when a write enters the empty queue. Handlers must not block.</summary>
    internal event Action? WriteWaiting;

    /// <summary>Gets whether a write is queued and not yet drained.</summary>
    internal bool HasQueuedWrites
    {
        get
        {
            lock (Gate)
                return _queuedCount > 0;
        }
    }

    /// <summary>Gets the lock that guards the queue and the queued values of its Signals.</summary>
    internal Lock Gate { get; } = new();

    /// <summary>Applies the writes queued since the last drain, in order, and notifies their subscribers.</summary>
    /// <remarks>Writes queued while the drain runs are applied by the next drain.</remarks>
    /// <exception cref="InvalidOperationException">The calling thread is not the UI thread, or a drain is already running.</exception>
    /// <exception cref="Exception">One queued write threw. Every other queued write was still applied.</exception>
    /// <exception cref="AggregateException">More than one queued write threw. Every other queued write was still applied.</exception>
    public void Drain()
    {
        if (!IsOnUiThread)
            throw new InvalidOperationException("A Frame Queue is drained on its UI thread only.");

        if (_isDraining)
            throw new InvalidOperationException("The Frame Queue is already being drained.");

        IQueuedWrite[] writes;
        int count;
        lock (Gate)
        {
            (_queued, _draining) = (_draining, _queued);
            writes = _draining;
            count = _queuedCount;
            _queuedCount = 0;
        }

        List<Exception>? failures = null;
        _isDraining = true;
        try
        {
            for (var i = 0; i < count; i++)
            {
                var write = writes[i];
                writes[i] = null!;

                // A write that is skipped stays marked as queued and is never queued again, so one failure must not end the loop.
                try
                {
                    write.Apply();
                }
                catch (Exception exception)
                {
                    (failures ??= []).Add(exception);
                }
            }
        }
        finally
        {
            _isDraining = false;
        }

        if (failures is null)
            return;

        if (failures.Count == 1)
            ExceptionDispatchInfo.Throw(failures[0]);

        throw new AggregateException("More than one queued write failed.", failures);
    }

    /// <summary>Stops this queue from being the Frame Queue of its UI thread for Signals created from now on.</summary>
    /// <remarks>Signals created earlier keep queueing here.</remarks>
    public void Dispose()
    {
        if (IsOnUiThread && _current == this)
            _current = _previous;
    }

    /// <summary>Adds a write to the end of the queue. The caller holds <see cref="Gate"/>.</summary>
    /// <param name="write">The Signal whose queued value to apply at the next drain.</param>
    internal void Add(IQueuedWrite write)
    {
        if (_queuedCount == _queued.Length)
            Array.Resize(ref _queued, _queued.Length * 2);

        _queued[_queuedCount++] = write;
        if (_queuedCount == 1)
            WriteWaiting?.Invoke();
    }
}

/// <summary>A Signal with a value queued in a Frame Queue.</summary>
internal interface IQueuedWrite
{
    /// <summary>Applies the queued value on the UI thread and notifies the subscribers.</summary>
    public void Apply();
}
