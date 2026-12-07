namespace Gooey;

/// <content>Groups, moving Elements among their siblings, and the children of Signal Collections.</content>
public sealed partial class Window
{
    /// <summary>Adds a Group to the window, an Element that draws nothing and only holds children.</summary>
    /// <inheritdoc cref="Element.AddGroup"/>
    public Element AddGroup() => AddGroupTo(ElementId.Root);

    /// <summary>Shows one child Component in the window for each item of a Signal Collection.</summary>
    /// <inheritdoc cref="Element.MountEach"/>
    public Element MountEach<TItem>(SignalCollection<TItem> items, Component<TItem> component) => MountEachIn(ElementId.Root, items, component);

    /// <summary>Shows one child Component in the window for each item of a Signal Collection, but builds only the children in view.</summary>
    /// <inheritdoc cref="Element.MountVirtual"/>
    public Element MountVirtual<TItem>(SignalCollection<TItem> items, Component<VirtualItem<TItem>> component, IVirtualizingLayout? layout = null) => MountVirtualIn(ElementId.Root, items, component, layout);

    /// <summary>Mounts the Component that shows the children of a Signal Collection that are in view inside an Element.</summary>
    /// <typeparam name="TItem">The type of the items.</typeparam>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="items">The collection.</param>
    /// <param name="component">The Component of one item.</param>
    /// <param name="layout">The layout of the Group, or <see langword="null"/> for a <see cref="VirtualListLayout"/>.</param>
    /// <param name="environment">The Environment the Group starts with, or <see langword="null"/> for that of the parent.</param>
    /// <returns>The Group that holds the children.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or <paramref name="component"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The parent was removed, a child Component did not add exactly one Element and return it, or the method is called from a thread other than the UI thread.</exception>
    internal Element MountVirtualIn<TItem>(ElementId parent, SignalCollection<TItem> items, Component<VirtualItem<TItem>> component, IVirtualizingLayout? layout, EnvironmentValues? environment = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(component);

        return MountIn(parent, VirtualChildren<TItem>.Mount, (this, items, component, layout ?? new VirtualListLayout()), environment);
    }

    /// <summary>Adds a Group as the last child of an Element.</summary>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <returns>A handle to the new Group.</returns>
    /// <exception cref="InvalidOperationException">The parent was removed, or the method is called from a thread other than the UI thread.</exception>
    internal Element AddGroupTo(ElementId parent)
    {
        VerifyUiThread();

        // Nothing visible changes unless a layout makes room for the Group, so only then is a frame requested.
        var group = Elements.AddGroup(parent);
        if (Elements.Layout(parent) is not null)
            Changed(group, InvalidationReason.ElementAdded);

        return new Element(this, group);
    }

    /// <summary>Mounts the Component that shows the children of a Signal Collection inside an Element.</summary>
    /// <typeparam name="TItem">The type of the items.</typeparam>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="items">The collection.</param>
    /// <param name="component">The Component of one item.</param>
    /// <param name="environment">The Environment the Group starts with, or <see langword="null"/> for that of the parent.</param>
    /// <returns>The Group that holds the children.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or <paramref name="component"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The parent was removed, a child Component did not add exactly one Element and return it, or the method is called from a thread other than the UI thread.</exception>
    internal Element MountEachIn<TItem>(ElementId parent, SignalCollection<TItem> items, Component<TItem> component, EnvironmentValues? environment = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(component);

        return MountIn(parent, CollectionChildren<TItem>.Mount, (items, component), environment);
    }

    /// <summary>Moves an Element before one of its siblings, and presents a frame if it changed place.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="sibling">The sibling.</param>
    /// <exception cref="ArgumentException">The two Elements have different parents.</exception>
    /// <exception cref="InvalidOperationException">Either Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void MoveElementBefore(ElementId id, ElementId sibling)
    {
        VerifyUiThread();

        if (Elements.MoveBefore(id, sibling))
            Changed(id, InvalidationReason.ElementMoved);
    }

    /// <summary>Moves an Element after all its siblings, and presents a frame if it changed place.</summary>
    /// <param name="id">The Element.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void MoveElementToEnd(ElementId id)
    {
        VerifyUiThread();

        if (Elements.MoveToEnd(id))
            Changed(id, InvalidationReason.ElementMoved);
    }
}
