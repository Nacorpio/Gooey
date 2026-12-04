using System.Collections;
using System.Runtime.ExceptionServices;

namespace Gooey;

/// <summary>A list of app state that reports each insert, removal, move and replacement to its subscribers.</summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <remarks>
/// <para>Every edit reports one <see cref="CollectionChange{T}"/> with the index it affected, so a subscriber such as a virtualized Chat List updates only the items that changed instead of scanning the whole list.</para>
/// <para>A Signal Collection holds each subscribed target weakly, so subscribing does not keep the target alive. Once the target is collected, its subscription ends on its own. Pass a <see langword="static"/> lambda as the callback so it does not capture the target.</para>
/// <para>A subscription made while a Component runs ends when that Component is unmounted, and keeps its target alive until then; see <see cref="ComponentSetup"/>.</para>
/// <para>Edits made inside a batch, begun with <see cref="BeginBatch"/>, are reported together in the order they were made when the batch ends. An edit a subscriber makes while changes are being reported is reported after them.</para>
/// <para>A subscriber is told only about the edits made after it subscribed, even ones made earlier that are not reported yet, so a copy it takes of the items as it subscribes stays in step.</para>
/// <para>A subscriber that throws does not keep a change from the other subscribers, or later changes from being reported. Its exception is thrown once they all have been, from the edit or from the end of the batch.</para>
/// <para>Each edit that changes the collection is recorded as an Invalidation Cause, with the collection's <see cref="Id"/>, in every <see cref="InvalidationCauseLog"/> open on the thread that applies the edit.</para>
/// <para>Reads happen on the UI thread. An edit from another thread is queued in the <see cref="FrameQueue"/> of the thread that created the collection, and is applied and reported when that queue is drained at the next frame boundary. Queued edits are applied in the order they were made and reported together, like a batch. Each index is checked against the collection as it is when the edit is applied: an edit whose index is then out of range is discarded. <see cref="Add"/> from another thread adds the item at the end of the collection as it is then.</para>
/// <para>Reporting a change, and queueing and applying edits from other threads, allocate nothing once subscribed and warmed up.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var messages = new SignalCollection&lt;Message&gt;();
/// using var subscription = messages.Subscribe(chatList, static (chatList, change) =&gt; chatList.Apply(change));
///
/// messages.Add(new Message("Hello"));
/// </code>
/// </example>
public sealed class SignalCollection<T> : IReadOnlyList<T>, IQueuedWrite
{
    /// <summary>The index of a queued insert that adds the item at the end of the collection as it is when the edit is applied.</summary>
    private const int AtEnd = -1;

    /// <summary>The index of a queued removal that removes every item the collection holds when the edit is applied.</summary>
    private const int Everything = -2;

    /// <summary>The items, in order.</summary>
    private readonly List<T> _items;

    /// <summary>The changes waiting to be reported, in the order they were made.</summary>
    private readonly List<CollectionChange<T>> _pending = [];

    /// <summary>The subscribers, in the order they subscribed.</summary>
    private Subscriber[] _subscribers = [];

    /// <summary>The number of batches that have begun and not yet ended.</summary>
    private int _batchDepth;

    /// <summary>Whether changes are being reported to subscribers right now.</summary>
    private bool _reporting;

    /// <summary>The number of changes made since the collection was created.</summary>
    private long _changeCount;

    /// <summary>The Frame Queue that holds edits from other threads, or <see langword="null"/> to edit directly on every thread.</summary>
    private readonly FrameQueue? _frameQueue = FrameQueue.Current;

    /// <summary>The edits made from other threads since the last drain, in order.</summary>
    private List<QueuedEdit> _queuedEdits = [];

    /// <summary>The edits the current or last drain applied, reused as <see cref="_queuedEdits"/> by the next drain.</summary>
    private List<QueuedEdit> _applyingEdits = [];

    /// <summary>Whether the collection waits in the Frame Queue.</summary>
    private bool _isQueued;

    /// <summary>Creates an empty Signal Collection with no subscribers.</summary>
    public SignalCollection() => _items = [];

    /// <summary>Creates a Signal Collection that holds the given items and has no subscribers.</summary>
    /// <param name="items">The initial items, in order.</param>
    public SignalCollection(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        _items = [.. items];
    }

    /// <summary>Gets the identifier of the collection, unique in the process among Signals and Signal Collections, which Invalidation Causes refer to.</summary>
    public long Id { get; } = SignalIds.Next();

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <summary>Gets or sets the item at an index. Setting a different item reports a <see cref="CollectionChangeKind.Replace"/> change.</summary>
    /// <param name="index">The index of the item, from 0 to <see cref="Count"/> minus 1.</param>
    /// <returns>The item at <paramref name="index"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is less than 0, or not less than <see cref="Count"/>. From another thread, only a negative index throws.</exception>
    /// <remarks>Setting an item equal to the current one, by <see cref="EqualityComparer{T}.Default"/>, reports nothing.</remarks>
    public T this[int index]
    {
        get => _items[index];
        set
        {
            if (_frameQueue is { IsOnUiThread: false })
            {
                ArgumentOutOfRangeException.ThrowIfNegative(index);

                Queue(new(CollectionChangeKind.Replace, index, index, value));
                return;
            }

            var old = _items[index];
            if (EqualityComparer<T>.Default.Equals(old, value))
                return;

            _items[index] = value;
            Report(new(CollectionChangeKind.Replace, index, index, value, old));
        }
    }

    /// <summary>Adds an item at the end and reports an <see cref="CollectionChangeKind.Insert"/> change.</summary>
    /// <param name="item">The item to add.</param>
    public void Add(T item)
    {
        if (_frameQueue is { IsOnUiThread: false })
        {
            Queue(new(CollectionChangeKind.Insert, AtEnd, AtEnd, item));
            return;
        }

        Insert(_items.Count, item);
    }

    /// <summary>Inserts an item and reports an <see cref="CollectionChangeKind.Insert"/> change.</summary>
    /// <param name="index">The index the item takes, from 0 to <see cref="Count"/>.</param>
    /// <param name="item">The item to insert.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is less than 0 or greater than <see cref="Count"/>. From another thread, only a negative index throws.</exception>
    public void Insert(int index, T item)
    {
        if (_frameQueue is { IsOnUiThread: false })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);

            Queue(new(CollectionChangeKind.Insert, index, index, item));
            return;
        }

        _items.Insert(index, item);
        Report(new(CollectionChangeKind.Insert, index, index, item, default));
    }

    /// <summary>Removes the item at an index and reports a <see cref="CollectionChangeKind.Remove"/> change.</summary>
    /// <param name="index">The index of the item to remove, from 0 to <see cref="Count"/> minus 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is less than 0, or not less than <see cref="Count"/>. From another thread, only a negative index throws.</exception>
    public void RemoveAt(int index)
    {
        if (_frameQueue is { IsOnUiThread: false })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);

            Queue(new(CollectionChangeKind.Remove, index, index, default!));
            return;
        }

        var item = _items[index];
        _items.RemoveAt(index);
        Report(new(CollectionChangeKind.Remove, index, index, item, default));
    }

    /// <summary>Removes every item, and reports one <see cref="CollectionChangeKind.Remove"/> change for each, last item first, together.</summary>
    /// <remarks>Clearing an empty collection reports nothing. From another thread, the items removed are those the collection holds when the edit is applied.</remarks>
    public void Clear()
    {
        if (_frameQueue is { IsOnUiThread: false })
        {
            Queue(new(CollectionChangeKind.Remove, Everything, Everything, default!));
            return;
        }

        using (BeginBatch())
        {
            for (var i = _items.Count - 1; i >= 0; i--)
                RemoveAt(i);
        }
    }

    /// <summary>Moves an item to another index and reports a <see cref="CollectionChangeKind.Move"/> change.</summary>
    /// <param name="oldIndex">The index of the item to move.</param>
    /// <param name="newIndex">The index the item has after the move, from 0 to <see cref="Count"/> minus 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="oldIndex"/> or <paramref name="newIndex"/> is less than 0, or not less than <see cref="Count"/>. From another thread, only a negative index throws.</exception>
    /// <remarks>Moving an item to its own index reports nothing.</remarks>
    public void Move(int oldIndex, int newIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(oldIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(newIndex);

        if (_frameQueue is { IsOnUiThread: false })
        {
            Queue(new(CollectionChangeKind.Move, newIndex, oldIndex, default!));
            return;
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(oldIndex, _items.Count);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(newIndex, _items.Count);

        if (oldIndex == newIndex)
            return;

        var item = _items[oldIndex];
        _items.RemoveAt(oldIndex);
        _items.Insert(newIndex, item);
        Report(new(CollectionChangeKind.Move, newIndex, oldIndex, item, default));
    }

    /// <summary>Begins a batch: changes made until it ends are reported together, in order, when it ends.</summary>
    /// <returns>The batch, which ends when disposed.</returns>
    /// <remarks>Batches can nest. The changes are reported when the outermost batch ends. On another thread, the batch does nothing, because the edits queued there are reported together when the Frame Queue is drained.</remarks>
    public Batch BeginBatch()
    {
        if (_frameQueue is { IsOnUiThread: false })
            return default;

        _batchDepth++;
        return new(this);
    }

    /// <summary>Subscribes a target to the changes of the collection.</summary>
    /// <typeparam name="TTarget">The type of the object that receives the changes.</typeparam>
    /// <param name="target">The object that receives the changes. The collection holds it weakly.</param>
    /// <param name="onChanged">The method called with the target and each change. Make it <see langword="static"/> so it does not capture the target.</param>
    /// <returns>The subscription, which unsubscribes when disposed.</returns>
    public IDisposable Subscribe<TTarget>(TTarget target, Action<TTarget, CollectionChange<T>> onChanged)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(onChanged);

        var subscriber = new Subscriber<TTarget>(this, target, onChanged) { FirstChange = _changeCount };
        _subscribers = [.. _subscribers, subscriber];
        ComponentSetup.Current?.Own(subscriber, target);
        return subscriber;
    }

    /// <summary>Gets an enumerator over the items, in order.</summary>
    /// <returns>The enumerator.</returns>
    public List<T>.Enumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    void IQueuedWrite.Apply()
    {
        List<QueuedEdit> edits;
        lock (_frameQueue!.Gate)
        {
            (_queuedEdits, _applyingEdits) = (_applyingEdits, _queuedEdits);
            edits = _applyingEdits;
            _isQueued = false;
        }

        try
        {
            using (BeginBatch())
            {
                foreach (var edit in edits)
                    Apply(edit);
            }
        }
        finally
        {
            edits.Clear();
        }
    }

    /// <summary>Applies an edit queued from another thread, unless an index is out of range for the collection as it is now.</summary>
    /// <param name="edit">The edit to apply.</param>
    private void Apply(in QueuedEdit edit)
    {
        var count = _items.Count;
        switch (edit.Kind)
        {
            case CollectionChangeKind.Insert when edit.Index == AtEnd:
                Insert(count, edit.Item);
                break;
            case CollectionChangeKind.Insert when edit.Index <= count:
                Insert(edit.Index, edit.Item);
                break;
            case CollectionChangeKind.Remove when edit.Index == Everything:
                Clear();
                break;
            case CollectionChangeKind.Remove when edit.Index < count:
                RemoveAt(edit.Index);
                break;
            case CollectionChangeKind.Move when edit.Index < count && edit.OldIndex < count:
                Move(edit.OldIndex, edit.Index);
                break;
            case CollectionChangeKind.Replace when edit.Index < count:
                this[edit.Index] = edit.Item;
                break;
        }
    }

    /// <summary>Queues an edit from another thread, to be applied at the next drain of the Frame Queue.</summary>
    /// <param name="edit">The edit.</param>
    private void Queue(in QueuedEdit edit)
    {
        var queue = _frameQueue!;
        lock (queue.Gate)
        {
            _queuedEdits.Add(edit);
            if (_isQueued)
                return;

            _isQueued = true;
            queue.Add(this);
        }
    }

    /// <summary>Reports a change, or keeps it for later while a batch is open or other changes are being reported.</summary>
    /// <param name="change">The change to report.</param>
    private void Report(in CollectionChange<T> change)
    {
        InvalidationCauseLog.RecordSignalWrite(Id);
        _pending.Add(change);
        _changeCount++;
        if (_batchDepth == 0)
            ReportPending();
    }

    /// <summary>Ends a batch, and reports the pending changes if it was the outermost one.</summary>
    /// <exception cref="InvalidOperationException">No batch is open.</exception>
    private void EndBatch()
    {
        if (_batchDepth == 0)
            throw new InvalidOperationException("No batch is open. Each batch must be disposed once.");

        _batchDepth--;
        if (_batchDepth == 0)
            ReportPending();
    }

    /// <summary>Delivers the pending changes to every subscriber, in order.</summary>
    private void ReportPending()
    {
        // An edit made by a subscriber while changes are being reported is appended to the pending changes, so every subscriber sees it after the change being reported.
        if (_reporting)
            return;

        List<Exception>? failures = null;
        _reporting = true;
        try
        {
            for (var i = 0; i < _pending.Count; i++)
                Deliver(_pending[i], _changeCount - _pending.Count + i, ref failures);
        }
        finally
        {
            _pending.Clear();
            _reporting = false;
        }

        if (failures is [var only])
            ExceptionDispatchInfo.Throw(only);

        if (failures is not null)
            throw new AggregateException("More than one subscriber of a Signal Collection failed.", failures);
    }

    /// <summary>Delivers a change to every subscriber that had subscribed when it was made.</summary>
    /// <param name="change">The change to deliver.</param>
    /// <param name="number">The number of changes made before this one.</param>
    /// <param name="failures">Collects the exceptions the subscribers throw.</param>
    private void Deliver(in CollectionChange<T> change, long number, ref List<Exception>? failures)
    {
        // A subscriber may unsubscribe while being notified, which replaces the array, so iterate the array this change started with.
        foreach (var subscriber in _subscribers)
        {
            if (subscriber.IsDisposed || number < subscriber.FirstChange)
                continue;

            try
            {
                if (!subscriber.Notify(change))
                    Remove(subscriber);
            }
            catch (Exception exception)
            {
                (failures ??= []).Add(exception);
            }
        }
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

    /// <summary>A batch of edits to a Signal Collection, reported together when it ends.</summary>
    /// <param name="collection">The collection being edited.</param>
    /// <remarks>Dispose a batch exactly once, preferably with a <see langword="using"/> statement.</remarks>
    public readonly struct Batch(SignalCollection<T> collection) : IDisposable
    {
        /// <summary>Ends the batch, and reports its changes if it is the outermost one.</summary>
        /// <exception cref="InvalidOperationException">The collection has no open batch, because this one was already disposed.</exception>
        public void Dispose() => collection?.EndBatch();
    }

    /// <summary>An edit made from another thread, waiting for the next drain of the Frame Queue.</summary>
    /// <param name="Kind">The kind of edit.</param>
    /// <param name="Index">The index to insert at, remove, replace or move to, <see cref="AtEnd"/> to add at the end, or <see cref="Everything"/> to remove every item.</param>
    /// <param name="OldIndex">The index a moved item comes from. For the other kinds, the same as <paramref name="Index"/>.</param>
    /// <param name="Item">The item to insert or the new item of a replacement. For the other kinds, <see langword="default"/>.</param>
    private readonly record struct QueuedEdit(CollectionChangeKind Kind, int Index, int OldIndex, T Item);

    /// <summary>A subscription to the changes of a Signal Collection.</summary>
    /// <param name="collection">The collection subscribed to.</param>
    private abstract class Subscriber(SignalCollection<T> collection) : IDisposable
    {
        /// <summary>Delivers a change to the target.</summary>
        /// <param name="change">The change.</param>
        /// <returns><see langword="true"/> if the target is still alive.</returns>
        public abstract bool Notify(in CollectionChange<T> change);

        /// <summary>Gets whether the subscription was disposed, so a notification already under way skips it.</summary>
        public bool IsDisposed { get; private set; }

        /// <summary>Gets the number of changes made before the subscription, which it is not told about.</summary>
        public long FirstChange { get; init; }

        /// <inheritdoc/>
        public void Dispose()
        {
            IsDisposed = true;
            collection.Remove(this);
        }
    }

    /// <summary>A subscription that delivers changes to a weakly held target.</summary>
    /// <typeparam name="TTarget">The type of the target.</typeparam>
    /// <param name="collection">The collection subscribed to.</param>
    /// <param name="target">The object that receives the changes.</param>
    /// <param name="onChanged">The method called with the target and each change.</param>
    private sealed class Subscriber<TTarget>(SignalCollection<T> collection, TTarget target, Action<TTarget, CollectionChange<T>> onChanged)
        : Subscriber(collection)
        where TTarget : class
    {
        /// <summary>The target, held weakly so the subscription does not keep it alive.</summary>
        private readonly WeakReference<TTarget> _target = new(target);

        /// <inheritdoc/>
        public override bool Notify(in CollectionChange<T> change)
        {
            if (!_target.TryGetTarget(out var alive))
                return false;

            onChanged(alive, change);
            return true;
        }
    }
}
