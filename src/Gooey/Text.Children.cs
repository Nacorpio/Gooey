namespace Gooey;

/// <content>Groups and the children of Signal Collections.</content>
public readonly partial struct Text
{
    /// <summary>Adds a Group as the last child of the Text.</summary>
    /// <inheritdoc cref="Element.AddGroup"/>
    public Element AddGroup() => _window.AddGroupTo(_id);

    /// <summary>Shows one child Component inside the Text for each item of a Signal Collection.</summary>
    /// <inheritdoc cref="Element.MountEach"/>
    public Element MountEach<TItem>(SignalCollection<TItem> items, Component<TItem> component) => _window.MountEachIn(_id, items, component);

    /// <summary>Shows one child Component inside the Text for each item of a Signal Collection, but builds only the children in view.</summary>
    /// <inheritdoc cref="Element.MountVirtual"/>
    public Element MountVirtual<TItem>(SignalCollection<TItem> items, Component<VirtualItem<TItem>> component, IVirtualizingLayout? layout = null) => _window.MountVirtualIn(_id, items, component, layout);
}
