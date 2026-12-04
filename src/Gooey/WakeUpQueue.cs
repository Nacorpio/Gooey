namespace Gooey;

/// <summary>The scheduled Wake-ups of a clock, kept as a binary heap so the earliest is found at once.</summary>
/// <remarks>
/// <para>
/// Wake-ups that are due at the same time keep the order they were added in. Adding allocates only when more Wake-ups
/// are scheduled than ever before.
/// </para>
/// </remarks>
internal sealed class WakeUpQueue
{
    /// <summary>The number of Wake-ups the queue holds before it first grows.</summary>
    private const int InitialCapacity = 8;

    /// <summary>The heap, in which each Wake-up runs no earlier than the one halfway before it.</summary>
    private WakeUp[] _heap = new WakeUp[InitialCapacity];

    /// <summary>The number given to the Wake-up added last.</summary>
    private long _lastOrder;

    /// <summary>Gets the number of Wake-ups in the queue.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the number given to the Wake-up added last, which the ones added afterwards exceed.</summary>
    public long LastOrder => _lastOrder;

    /// <summary>Gets the Wake-up that runs first, or <see langword="null"/> when the queue is empty.</summary>
    public WakeUp? First => Count == 0 ? null : _heap[0];

    /// <summary>Adds a Wake-up that is not in the queue.</summary>
    /// <param name="wakeUp">The Wake-up, whose <see cref="WakeUp.Due"/> is set.</param>
    public void Add(WakeUp wakeUp)
    {
        if (Count == _heap.Length)
            Array.Resize(ref _heap, _heap.Length * 2);

        wakeUp.Order = ++_lastOrder;
        SiftUp(Count++, wakeUp);
    }

    /// <summary>Removes a Wake-up that is in the queue.</summary>
    /// <param name="wakeUp">The Wake-up.</param>
    public void Remove(WakeUp wakeUp)
    {
        var slot = wakeUp.Slot;
        wakeUp.Slot = WakeUp.NoSlot;
        var last = _heap[--Count];
        _heap[Count] = null!;
        if (slot == Count)
            return;

        // The Wake-up that fills the hole may belong above it or below it.
        if (slot > 0 && Precedes(last, _heap[(slot - 1) / 2]))
            SiftUp(slot, last);
        else
            SiftDown(slot, last);
    }

    /// <summary>Gets whether one Wake-up runs before another.</summary>
    /// <param name="first">A Wake-up.</param>
    /// <param name="second">Another.</param>
    /// <returns><see langword="true"/> when <paramref name="first"/> is due earlier, or at the same time and was added earlier.</returns>
    private static bool Precedes(WakeUp first, WakeUp second) =>
        first.Due < second.Due || (first.Due == second.Due && first.Order < second.Order);

    /// <summary>Puts a Wake-up into a hole of the heap, moving the hole up past the Wake-ups that run after it.</summary>
    /// <param name="slot">The hole.</param>
    /// <param name="wakeUp">The Wake-up.</param>
    private void SiftUp(int slot, WakeUp wakeUp)
    {
        while (slot > 0)
        {
            var parent = (slot - 1) / 2;
            if (!Precedes(wakeUp, _heap[parent]))
                break;

            Put(slot, _heap[parent]);
            slot = parent;
        }

        Put(slot, wakeUp);
    }

    /// <summary>Puts a Wake-up into a hole of the heap, moving the hole down past the Wake-ups that run before it.</summary>
    /// <param name="slot">The hole.</param>
    /// <param name="wakeUp">The Wake-up.</param>
    private void SiftDown(int slot, WakeUp wakeUp)
    {
        while (slot * 2 + 1 < Count)
        {
            var child = slot * 2 + 1;
            if (child + 1 < Count && Precedes(_heap[child + 1], _heap[child]))
                child++;

            if (!Precedes(_heap[child], wakeUp))
                break;

            Put(slot, _heap[child]);
            slot = child;
        }

        Put(slot, wakeUp);
    }

    /// <summary>Puts a Wake-up into a place of the heap.</summary>
    /// <param name="slot">The place.</param>
    /// <param name="wakeUp">The Wake-up.</param>
    private void Put(int slot, WakeUp wakeUp)
    {
        _heap[slot] = wakeUp;
        wakeUp.Slot = slot;
    }
}
