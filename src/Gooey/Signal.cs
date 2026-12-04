namespace Gooey;

/// <summary>A piece of app state that code can read, write and subscribe to.</summary>
/// <typeparam name="T">The type of the value.</typeparam>
/// <param name="value">The initial value.</param>
/// <remarks>
/// <para>A write that changes the value notifies every subscriber with the new value. A write of a value equal to the current one, by <see cref="EqualityComparer{T}.Default"/>, notifies no one.</para>
/// <para>Each write that changes the value is recorded as an Invalidation Cause in every <see cref="InvalidationCauseLog"/> open on the thread that applies the write.</para>
/// <para>A Signal holds each subscribed target weakly, so subscribing does not keep the target alive. Once the target is collected, its subscription ends on its own. Pass a <see langword="static"/> lambda as the callback, and reach the target through its first parameter, so the callback does not capture the target and keep it alive.</para>
/// <para>A subscription made while a Component runs ends when that Component is unmounted, and keeps its target alive until then; see <see cref="ComponentSetup"/>.</para>
/// <para>Reading and writing allocate nothing once subscribed. Reads happen on the UI thread. A write from another thread is queued in the <see cref="FrameQueue"/> of the thread that created the Signal, and takes effect when that queue is drained at the next frame boundary.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var unread = new Signal&lt;int&gt;(0);
/// using var subscription = unread.Subscribe(badge, static (badge, count) =&gt; badge.Show(count));
///
/// unread.Value = 3;
/// </code>
/// </example>
public sealed class Signal<T>(T value) : IQueuedWrite
{
    /// <summary>The current value.</summary>
    private T _value = value;

    /// <summary>The subscribers, in the order they subscribed.</summary>
    private Subscriber[] _subscribers = [];

    /// <summary>Gets the identifier of the Signal, unique in the process, which Invalidation Causes refer to.</summary>
    public long Id { get; } = SignalIds.Next();

    /// <summary>Gets or sets the value.</summary>
    public T Value
    {
        get => _value;
        set
        {
            if (_frameQueue is { IsOnUiThread: false })
            {
                Queue(_frameQueue, value);
                return;
            }

            if (EqualityComparer<T>.Default.Equals(_value, value))
                return;

            _value = value;
            InvalidationCauseLog.RecordSignalWrite(Id);

            // A subscriber may unsubscribe while being notified, which replaces the array, so iterate the array this write started with.
            foreach (var subscriber in _subscribers)
            {
                if (!subscriber.IsDisposed && !subscriber.Notify(value))
                    Remove(subscriber);
            }
        }
    }

    /// <summary>The Frame Queue that holds writes from other threads, or <see langword="null"/> to write directly on every thread.</summary>
    private readonly FrameQueue? _frameQueue = FrameQueue.Current;

    /// <summary>The value of the last write from another thread, applied at the next drain.</summary>
    private T _queuedValue = default!;

    /// <summary>Whether a write from another thread waits in the Frame Queue.</summary>
    private bool _isQueued;

    /// <inheritdoc/>
    void IQueuedWrite.Apply()
    {
        T queued;
        lock (_frameQueue!.Gate)
        {
            queued = _queuedValue;
            _queuedValue = default!;
            _isQueued = false;
        }

        Value = queued;
    }

    /// <summary>Queues a write from another thread, replacing any value queued since the last drain.</summary>
    /// <param name="queue">The Frame Queue of the UI thread.</param>
    /// <param name="value">The new value.</param>
    private void Queue(FrameQueue queue, T value)
    {
        lock (queue.Gate)
        {
            _queuedValue = value;
            if (_isQueued)
                return;

            _isQueued = true;
            queue.Add(this);
        }
    }

    /// <summary>Subscribes a target to changes of the value.</summary>
    /// <typeparam name="TTarget">The type of the object that receives the changes.</typeparam>
    /// <param name="target">The object that receives the changes. The Signal holds it weakly.</param>
    /// <param name="onChanged">The method called with the target and the new value after each change. Make it <see langword="static"/> so it does not capture the target.</param>
    /// <returns>The subscription, which unsubscribes when disposed.</returns>
    public IDisposable Subscribe<TTarget>(TTarget target, Action<TTarget, T> onChanged)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(onChanged);

        var subscriber = SubscribeUnowned(target, onChanged);
        ComponentSetup.Current?.Own(subscriber, target);
        return subscriber;
    }

    /// <summary>Subscribes a target without giving the subscription to the Component that is running.</summary>
    /// <typeparam name="TTarget">The type of the object that receives the changes.</typeparam>
    /// <param name="target">The object that receives the changes. The Signal holds it weakly.</param>
    /// <param name="onChanged">The method called with the target and the new value after each change.</param>
    /// <returns>The subscription, which unsubscribes when disposed.</returns>
    internal IDisposable SubscribeUnowned<TTarget>(TTarget target, Action<TTarget, T> onChanged)
        where TTarget : class
    {
        var subscriber = new Subscriber<TTarget>(this, target, onChanged);
        _subscribers = [.. _subscribers, subscriber];
        return subscriber;
    }

    /// <summary>Removes a subscriber, if it is still subscribed.</summary>
    /// <param name="subscriber">The subscriber to remove.</param>
    private void Remove(Subscriber subscriber)
    {
        var index = Array.IndexOf(_subscribers, subscriber);
        if (index < 0)
            return;

        _subscribers = [.. _subscribers.AsSpan(0, index), .. _subscribers.AsSpan(index + 1)];
    }

    /// <summary>A subscription to the changes of a Signal.</summary>
    /// <param name="signal">The Signal subscribed to.</param>
    private abstract class Subscriber(Signal<T> signal) : IDisposable
    {
        /// <summary>Delivers a new value to the target.</summary>
        /// <param name="value">The new value.</param>
        /// <returns><see langword="true"/> if the target is still alive.</returns>
        public abstract bool Notify(T value);

        /// <summary>Gets whether the subscription was disposed, so a notification already under way skips it.</summary>
        public bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            IsDisposed = true;
            signal.Remove(this);
        }
    }

    /// <summary>A subscription that delivers changes to a weakly held target.</summary>
    /// <typeparam name="TTarget">The type of the target.</typeparam>
    /// <param name="signal">The Signal subscribed to.</param>
    /// <param name="target">The object that receives the changes.</param>
    /// <param name="onChanged">The method called with the target and the new value.</param>
    private sealed class Subscriber<TTarget>(Signal<T> signal, TTarget target, Action<TTarget, T> onChanged)
        : Subscriber(signal)
        where TTarget : class
    {
        /// <summary>The target, held weakly so the subscription does not keep it alive.</summary>
        private readonly WeakReference<TTarget> _target = new(target);

        /// <inheritdoc/>
        public override bool Notify(T value)
        {
            if (!_target.TryGetTarget(out var alive))
                return false;

            onChanged(alive, value);
            return true;
        }
    }
}
