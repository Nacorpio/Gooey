namespace Gooey.Platform;

/// <summary>An operating system window, as a platform implements it.</summary>
/// <remarks>
/// <para>
/// Every member except <see cref="RequestFrame"/> is called on the UI thread. Disposing the window closes it if it
/// is still open.
/// </para>
/// </remarks>
public interface IPlatformWindow : IDisposable
{
    /// <summary>Gets the size of the client area, in physical pixels.</summary>
    public PixelSize ClientSize { get; }

    /// <summary>Gets the native object a GPU backend presents into.</summary>
    public NativeSurface Surface { get; }

    /// <summary>Shows the window.</summary>
    public void Show();

    /// <summary>Asks the platform to call <see cref="IPlatformWindowEvents.OnFrameRequested"/> soon on the UI thread.</summary>
    /// <remarks>
    /// <para>
    /// Requests made before the frame runs are coalesced into one call. This method may be called from any thread.
    /// </para>
    /// </remarks>
    public void RequestFrame();

    /// <summary>Changes the size of the client area.</summary>
    /// <param name="size">The new client size, in physical pixels.</param>
    public void Resize(PixelSize size);

    /// <summary>Closes the window, which then calls <see cref="IPlatformWindowEvents.OnClosed"/>.</summary>
    public void Close();
}
