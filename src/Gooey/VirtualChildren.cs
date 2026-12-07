namespace Gooey;

/// <summary>The Component behind <see cref="Element.MountVirtual"/>: a Group whose children are built for the items a layout reads, and reused for the others.</summary>
/// <typeparam name="TItem">The type of the items.</typeparam>
/// <remarks>
/// <para>It uses only public APIs and the layout protocol, so an app or an Extension can write another one in the same way (ADR-0004).</para>
/// </remarks>
internal sealed class VirtualChildren<TItem> : IItemSource
{
    /// <summary>The window.</summary>
    private readonly Window _window;

    /// <summary>The Group that holds the children.</summary>
    private readonly Element _group;

    /// <summary>The collection.</summary>
    private readonly SignalCollection<TItem> _items;

    /// <summary>The Component of one item.</summary>
    private readonly Component<VirtualItem<TItem>> _component;

    /// <summary>Every child built so far.</summary>
    private readonly List<Slot> _slots = [];

    /// <summary>The children that show an item now, by the index of the item.</summary>
    private readonly Dictionary<int, Slot> _shown = [];

    /// <summary>The children that show no item and are hidden, ready to be reused.</summary>
    private readonly Stack<Slot> _spare = [];

    /// <summary>Creates the source of the children of one virtualized Group.</summary>
    /// <param name="window">The window.</param>
    /// <param name="group">The Group.</param>
    /// <param name="items">The collection.</param>
    /// <param name="component">The Component of one item.</param>
    private VirtualChildren(Window window, Element group, SignalCollection<TItem> items, Component<VirtualItem<TItem>> component)
    {
        _window = window;
        _group = group;
        _items = items;
        _component = component;
    }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <summary>Builds the Component: the Group, with the layout it was given, which then follows the collection.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="props">The window, the collection, the Component of one item and the layout.</param>
    /// <returns>The Group that holds the children.</returns>
    public static Element Mount(ComponentSetup setup, (Window Window, SignalCollection<TItem> Items, Component<VirtualItem<TItem>> Component, IVirtualizingLayout Layout) props)
    {
        var group = setup.AddGroup();
        var list = new VirtualChildren<TItem>(props.Window, group, props.Items, props.Component);
        group.Layout = props.Layout;
        props.Window.Elements.SetItemSource(group.Id, list);
        props.Items.Subscribe(list, static (list, change) => list.Apply(change));

        return group;
    }

    /// <inheritdoc/>
    public ElementId Realize(int item)
    {
        if (_shown.TryGetValue(item, out var known))
        {
            known.IsRead = true;

            return known.Root.Id;
        }

        // Changing the children of the group is the framework's own change, so the window accepts it during layout.
        var was = _window.BeginRealizing();
        try
        {
            var slot = _spare.Count > 0 ? _spare.Pop() : Steal(item) ?? Build(item);
            slot.Index.Value = item;
            slot.Item.Value = _items[item];
            slot.IsRead = true;
            slot.IsShown = true;
            _shown[item] = slot;
            _window.Elements.SetHidden(slot.Root.Id, false);

            return slot.Root.Id;
        }
        finally
        {
            _window.EndRealizing(was);
        }
    }

    /// <inheritdoc/>
    public void EndPass()
    {
        // A child that no layout read stays where it is, hidden, until another item needs it.
        var was = _window.BeginRealizing();
        try
        {
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.IsRead)
                {
                    slot.IsRead = false;

                    continue;
                }

                if (slot.IsShown)
                    Hide(slot);
            }
        }
        finally
        {
            _window.EndRealizing(was);
        }
    }

    /// <summary>Takes the child of the item farthest from another that no layout read in this pass, which scrolled out of view.</summary>
    /// <param name="item">The index of the item that needs a child.</param>
    /// <returns>The child, or <see langword="null"/> when every child shows an item the layout read.</returns>
    private Slot? Steal(int item)
    {
        Slot? farthest = null;
        var distance = -1;
        for (var i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            var away = Math.Abs(slot.Index.Value - item);
            if (slot.IsShown && !slot.IsRead && away > distance)
            {
                farthest = slot;
                distance = away;
            }
        }

        if (farthest is not null)
        {
            _shown.Remove(farthest.Index.Value);
            farthest.IsShown = false;
        }

        return farthest;
    }

    /// <summary>Hides a child that shows an item, and keeps it for another.</summary>
    /// <param name="slot">The child.</param>
    private void Hide(Slot slot)
    {
        _shown.Remove(slot.Index.Value);
        slot.IsShown = false;
        _window.Elements.SetHidden(slot.Root.Id, true);
        _spare.Push(slot);
    }

    /// <summary>Mounts the Component for a first item, which the first reuse of the child then replaces.</summary>
    /// <param name="item">The index of the item the child is built for.</param>
    /// <returns>The new child.</returns>
    private Slot Build(int item)
    {
        var index = new Signal<int>(item);
        var value = new Signal<TItem>(_items[item]);
        var root = _group.Mount(_component, new VirtualItem<TItem>(value, index));
        var slot = new Slot(root, value, index);
        _slots.Add(slot);

        return slot;
    }

    /// <summary>Follows one edit of the collection.</summary>
    /// <param name="change">The edit.</param>
    private void Apply(in CollectionChange<TItem> change)
    {
        // Every child lets go of its item: the next pass shows each item again, from the Component it had or another.
        var was = _window.BeginRealizing();
        try
        {
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.IsShown)
                    Hide(slot);
            }
        }
        finally
        {
            _window.EndRealizing(was);
        }

        if (_group.Layout is IVirtualizingLayout layout)
            layout.ItemsChanged(change.Kind, change.Index, change.OldIndex);

        _group.InvalidateLayout();
    }

    /// <summary>One child, and the item it shows.</summary>
    /// <param name="Root">The Element the Component of the item returned.</param>
    /// <param name="Item">The Signal of the value of the item.</param>
    /// <param name="Index">The Signal of the place of the item.</param>
    private sealed class Slot(Element Root, Signal<TItem> Item, Signal<int> Index)
    {
        /// <summary>Gets the Element the Component of the item returned.</summary>
        public Element Root { get; } = Root;

        /// <summary>Gets the Signal of the value of the item.</summary>
        public Signal<TItem> Item { get; } = Item;

        /// <summary>Gets the Signal of the place of the item.</summary>
        public Signal<int> Index { get; } = Index;

        /// <summary>Gets or sets whether the child shows an item, and is not hidden.</summary>
        public bool IsShown { get; set; }

        /// <summary>Gets or sets whether a layout read the child since the last pass ended.</summary>
        public bool IsRead { get; set; }
    }
}
