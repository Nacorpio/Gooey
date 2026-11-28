namespace Gooey;

/// <summary>The kind of edit a <see cref="CollectionChange{T}"/> reports.</summary>
public enum CollectionChangeKind
{
    /// <summary>An item was inserted at <see cref="CollectionChange{T}.Index"/>.</summary>
    Insert,

    /// <summary>The item at <see cref="CollectionChange{T}.Index"/> was removed.</summary>
    Remove,

    /// <summary>An item moved from <see cref="CollectionChange{T}.OldIndex"/> to <see cref="CollectionChange{T}.Index"/>.</summary>
    Move,

    /// <summary>The item at <see cref="CollectionChange{T}.Index"/> was replaced by another.</summary>
    Replace,
}

/// <summary>One edit of a <see cref="SignalCollection{T}"/>, reported to its subscribers.</summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <param name="Kind">The kind of edit.</param>
/// <param name="Index">The index the edit affected: where the item was inserted, removed or replaced, or where it moved to.</param>
/// <param name="OldIndex">The index a moved item came from. For the other kinds, the same as <paramref name="Index"/>.</param>
/// <param name="Item">The inserted, removed or moved item, or the new item of a replacement.</param>
/// <param name="OldItem">The item a replacement removed. For the other kinds, <see langword="default"/>.</param>
/// <remarks>
/// <para>Indices refer to the collection as it was just before this edit, after the edits reported before it. Applying the changes in the order they arrive turns a copy of the old items into the current items.</para>
/// <para>A change is a struct passed by value, so reporting one allocates nothing.</para>
/// </remarks>
public readonly record struct CollectionChange<T>(CollectionChangeKind Kind, int Index, int OldIndex, T Item, T? OldItem);
