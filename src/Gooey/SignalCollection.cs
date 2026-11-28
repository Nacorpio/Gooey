using System.Collections;

namespace Gooey;

/// <summary>A list of app state that reports each insert, removal, move and replacement to its subscribers.</summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <remarks>
/// <para>Every edit reports one <see cref="CollectionChange{T}"/> with the index it affected, so a subscriber such as a virtualized Chat List updates only the items that changed instead of scanning the whole list.</para>
/// <para>A Signal Collection holds each subscribed target weakly, so subscribing does not keep the target alive. Once the target is collected, its subscription ends on its own. Pass a <see langword="static"/> lambda as the callback so it does not capture the target.</para>
/// <para>Edits made inside a batch, begun with <see cref="BeginBatch"/>, are reported together in the order they were made when the batch ends. An edit a subscriber makes while changes are being reported is reported after them.</para>
/// <para>Each edit that changes the collection is recorded as an Invalidation Cause, with the collection's <see cref="Id"/>, in every open <see cref="InvalidationCauseLog"/>.</para>
/// <para>Reporting a change allocates nothing once subscribed. Reads and writes happen on the UI thread.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var messages = new SignalCollection&lt;Message&gt;();
/// using var subscription = messages.Subscribe(chatList, static (chatList, change) =&gt; chatList.Apply(change));
///
/// messages.Add(new Message("Hello"));
/// </code>
/// </example>
public sealed class SignalCollection<T> : IReadOnlyList<T>
{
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
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is less than 0, or not less than <see cref="Count"/>.</exception>
    /// <remarks>Setting an item equal to the current one, by <see cref="EqualityComparer{T}.Default"/>, reports nothing.</remarks>
    public T this[int index]
    {
        get => _items[index];
        set
        {
            var old = _items[index];
            if (EqualityComparer<T>.Default.Equals(old, value))
                return;

            _items[index] = value;
            Report(new(CollectionChangeKind.Replace, index, index, value, old));
        }
    }

    /// <summary>Adds an item at the end and reports an <see cref="CollectionChangeKind.Insert"/> change.</summary>
    /// <param name="item">The item to add.</param>
    public void Add(T item) => Insert(_items.Count, item);

    /// <summary>Inserts an item and reports an <see cref="CollectionChangeKind.Insert"/> change.</summary>
    /// <param name="index">The index the item takes, from 0 to <see cref="Count"/>.</param>
    /// <param name="item">The item to insert.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is less than 0 or greater than <see cref="Count"/>.</exception>
    public void Insert(int index, T item)
    {
        _items.Insert(index, item);
        Report(new(CollectionChangeKind.Insert, index, index, item, default));
    }

    /// <summary>Removes the item at an index and reports a <see cref="CollectionChangeKind.Remove"/> change.</summary>
    /// <param name="index">The index of the item to remove, from 0 to <see cref="Count"/> minus 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is less than 0, or not less than <see cref="Count"/>.</exception>
    public void RemoveAt(int index)
    {
        var item = _items[index];
        _items.RemoveAt(index);
        Report(new(CollectionChangeKind.Remove, index, index, item, default));
    }

    /// <summary>Moves an item to another index and reports a <see cref="CollectionChangeKind.Move"/> change.</summary>
    /// <param name="oldIndex">The index of the item to move.</param>
    /// <param name="newIndex">The index the item has after the move, from 0 to <see cref="Count"/> minus 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="oldIndex"/> or <paramref name="newIndex"/> is less than 0, or not less than <see cref="Count"/>.</exception>
    /// <remarks>Moving an item to its own index reports nothing.</remarks>
    public void Move(int oldIndex, int newIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(oldIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(oldIndex, _items.Count);
        ArgumentOutOfRangeException.ThrowIfNegative(newIndex);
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
    /// <remarks>Batches can nest. The changes are reported when the outermost batch ends.</remarks>
    public Batch BeginBatch()
    {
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

        var subscriber = new Subscriber<TTarget>(this, target, onChanged);
        _subscribers = [.. _subscribers, subscriber];
        return subscriber;
    }

    /// <summary>Gets an enumerator over the items, in order.</summary>
    /// <returns>The enumerator.</returns>
    public List<T>.Enumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Reports a change, or keeps it for later while a batch is open or other changes are being reported.</summary>
    /// <param name="change">The change to report.</param>
    private void Report(in CollectionChange<T> change)
    {
        InvalidationCauseLog.RecordSignalWrite(Id);
        _pending.Add(change);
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

        _reporting = true;
        try
        {
            for (var i = 0; i < _pending.Count; i++)
                Deliver(_pending[i]);
        }
        finally
        {
            _pending.Clear();
            _reporting = false;
        }
    }

    /// <summary>Delivers a change to every subscriber.</summary>
    /// <param name="change">The change to deliver.</param>
    private void Deliver(in CollectionChange<T> change)
    {
        // A subscriber may unsubscribe while being notified, which replaces the array, so iterate the array this change started with.
        foreach (var subscriber in _subscribers)
        {
            if (!subscriber.Notify(change))
                Remove(subscriber);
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

    /// <summary>A subscription to the changes of a Signal Collection.</summary>
    /// <param name="collection">The collection subscribed to.</param>
    private abstract class Subscriber(SignalCollection<T> collection) : IDisposable
    {
        /// <summary>Delivers a change to the target.</summary>
        /// <param name="change">The change.</param>
        /// <returns><see langword="true"/> if the target is still alive.</returns>
        public abstract bool Notify(in CollectionChange<T> change);

        /// <inheritdoc/>
        public void Dispose() => collection.Remove(this);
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
