namespace Gooey;

/// <summary>The Component behind <see cref="Element.MountEach"/>: a Group with one child Component for each item of a Signal Collection.</summary>
/// <typeparam name="TItem">The type of the items.</typeparam>
/// <param name="group">The Group that holds the children.</param>
/// <param name="component">The Component of one item.</param>
/// <remarks>
/// <para>It uses only public APIs, so an app or an Extension can write another one in the same way (ADR-0004).</para>
/// </remarks>
internal sealed class CollectionChildren<TItem>(Element group, Component<TItem> component)
{
    /// <summary>The child of each item, in the order of the items, or <see langword="null"/> where mounting it failed.</summary>
    private readonly List<Element?> _children = [];

    /// <summary>Builds the Component: mounts a child for each item the collection holds, then follows its changes.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The collection and the Component of one item.</param>
    /// <returns>The Group that holds the children.</returns>
    public static Element Mount(ComponentSetup setup, (SignalCollection<TItem> Items, Component<TItem> Component) props)
    {
        var group = setup.AddGroup();
        var list = new CollectionChildren<TItem>(group, props.Component);

        // A child may edit the collection while it is mounted. The batch holds that edit back until every item that is
        // here now has its child, so the indices of the edit match the children.
        using (props.Items.BeginBatch())
        {
            props.Items.Subscribe(list, static (list, change) => list.Apply(change));

            TItem[] items = [.. props.Items];
            list._children.AddRange(new Element?[items.Length]);
            for (var i = 0; i < items.Length; i++)
                list.MountChild(i, items[i]);
        }

        return group;
    }

    /// <summary>Changes the children that one edit of the collection concerns.</summary>
    /// <param name="change">The edit.</param>
    private void Apply(in CollectionChange<TItem> change)
    {
        // The cleanup of a child may edit the collection after the Group was removed from under it.
        if (group.IsRemoved)
            return;

        switch (change.Kind)
        {
            case CollectionChangeKind.Insert:
                Insert(change.Index, change.Item);
                break;
            case CollectionChangeKind.Remove:
                Remove(change.Index);
                break;
            case CollectionChangeKind.Move:
                Move(change.OldIndex, change.Index);
                break;
            case CollectionChangeKind.Replace:
                Replace(change.Index, change.Item);
                break;
        }
    }

    /// <summary>Mounts the child of a new item at its place.</summary>
    /// <param name="index">The index of the item.</param>
    /// <param name="item">The item.</param>
    private void Insert(int index, TItem item)
    {
        // The place is taken first, so the children stay in step with the items even when mounting throws.
        _children.Insert(index, null);
        MountChild(index, item);
    }

    /// <summary>Mounts the child of an item whose place has no child yet.</summary>
    /// <param name="index">The index of the item.</param>
    /// <param name="item">The item.</param>
    private void MountChild(int index, TItem item)
    {
        var child = group.Mount(component, item);
        _children[index] = child;
        Place(child, index);
    }

    /// <summary>Unmounts the child of a replaced item and mounts one for the new item in its place.</summary>
    /// <param name="index">The index of the item.</param>
    /// <param name="item">The new item.</param>
    private void Replace(int index, TItem item)
    {
        try
        {
            Remove(index);
        }
        finally
        {
            // A cleanup that throws must not leave the new item without its place.
            if (!group.IsRemoved)
                Insert(index, item);
        }
    }

    /// <summary>Unmounts the child of a removed item.</summary>
    /// <param name="index">The index the item had.</param>
    private void Remove(int index)
    {
        var child = _children[index];
        _children.RemoveAt(index);
        if (child is { IsRemoved: false } present)
            present.Remove();
    }

    /// <summary>Moves the child of a moved item.</summary>
    /// <param name="from">The index the item had.</param>
    /// <param name="to">The index the item has now.</param>
    private void Move(int from, int to)
    {
        var child = _children[from];
        _children.RemoveAt(from);
        _children.Insert(to, child);
        if (child is { IsRemoved: false } present)
            Place(present, to);
    }

    /// <summary>Puts a child before the next child that is present, or at the end when none follows.</summary>
    /// <param name="child">The child.</param>
    /// <param name="index">The index of its item.</param>
    private void Place(Element child, int index)
    {
        for (var i = index + 1; i < _children.Count; i++)
        {
            if (_children[i] is { IsRemoved: false } next)
            {
                child.MoveBefore(next);
                return;
            }
        }

        child.MoveToEnd();
    }
}
