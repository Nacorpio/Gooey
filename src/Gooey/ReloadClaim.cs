namespace Gooey;

/// <summary>A setup's offer or loan of the Element being mounted again after a Hot Reload update. The default value does nothing.</summary>
/// <param name="tracker">The tracker of the window.</param>
/// <param name="setup">The setup that holds the claim.</param>
internal readonly struct ReloadClaim(ReloadTracker tracker, ComponentSetup setup) : IDisposable
{
    /// <inheritdoc/>
    public void Dispose()
    {
        // The check lets trimming remove the call where Hot Reload is off.
        if (HotReload.IsSupported)
            tracker?.Restore(setup);
    }
}
