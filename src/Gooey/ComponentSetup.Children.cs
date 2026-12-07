namespace Gooey;

/// <content>Groups and the children of Signal Collections.</content>
public sealed partial class ComponentSetup
{
    /// <inheritdoc cref="Element.AddGroup"/>
    /// <summary>Adds a Group where the Component is mounted: an Element that draws nothing and only holds children.</summary>
    public Element AddGroup()
    {
        VerifyRunning();

        using var claim = HotReload.IsSupported ? OfferEmptied() : default;
        var group = _window.AddGroupTo(_parent);
        Adopt(group);

        return group;
    }

    /// <inheritdoc cref="Element.MountEach"/>
    /// <summary>Shows one child Component for each item of a Signal Collection, where this Component is mounted.</summary>
    public Element MountEach<TItem>(SignalCollection<TItem> items, Component<TItem> component)
    {
        VerifyRunning();

        using var claim = HotReload.IsSupported ? HandOverEmptied() : default;
        var group = _window.MountEachIn(_parent, items, component, Environment);
        Track(group);

        return group;
    }

    /// <inheritdoc cref="Element.MountVirtual"/>
    /// <summary>Shows one child Component for each item of a Signal Collection, where this Component is mounted, but builds only the children in view.</summary>
    public Element MountVirtual<TItem>(SignalCollection<TItem> items, Component<VirtualItem<TItem>> component, IVirtualizingLayout? layout = null)
    {
        VerifyRunning();

        using var claim = HotReload.IsSupported ? HandOverEmptied() : default;
        var group = _window.MountVirtualIn(_parent, items, component, layout, Environment);
        Track(group);

        return group;
    }
}
