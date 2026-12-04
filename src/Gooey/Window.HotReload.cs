namespace Gooey;

/// <content>Hot Reload.</content>
public sealed partial class Window
{
    /// <summary>Gets what the window keeps for Hot Reload, or <see langword="null"/> where Hot Reload is off.</summary>
    internal ReloadTracker? Reload { get; private set; }

    /// <summary>Unmounts the Components of an Element and below it, and empties the Element, which keeps its ID and its place.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="failures">Collects the exceptions the cleanup throws.</param>
    internal void Empty(ElementId id, ref List<Exception>? failures)
    {
        Unmount(id, ref failures);
        if (!Elements.IsAlive(id))
            return;

        Elements.Empty(id);
        Changed(id, InvalidationReason.ElementChanged);
    }

    /// <summary>Includes the window in Hot Reload updates, where Hot Reload is on.</summary>
    private void StartHotReload()
    {
        if (!HotReload.IsSupported)
            return;

        Reload = new ReloadTracker(this);
        HotReload.Register(Reload);
    }

    /// <summary>Leaves the window out of Hot Reload updates.</summary>
    private void StopHotReload()
    {
        if (HotReload.IsSupported && Reload is { } reload)
            HotReload.Unregister(reload);
    }
}
