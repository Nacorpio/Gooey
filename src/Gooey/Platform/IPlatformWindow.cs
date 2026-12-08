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

    /// <summary>Asks the platform to call <see cref="IPlatformWindowEvents.OnFrameRequested"/> on the UI thread once a time has passed.</summary>
    /// <remarks>
    /// <para>
    /// A window has one delayed request, which each call replaces. It is separate from <see cref="RequestFrame"/>: a
    /// frame that runs earlier does not cancel it. The platform waits for it together with its messages and input,
    /// without polling. It may call a little early, because the window checks its own clock, but it should not call
    /// much later than asked.
    /// </para>
    /// </remarks>
    /// <param name="delay">The time from now, which may be zero, or <see cref="Timeout.InfiniteTimeSpan"/> to cancel the request.</param>
    public void RequestFrameAfter(TimeSpan delay);

    /// <summary>Sets the shape of the mouse cursor over the client area, until it is set again.</summary>
    /// <remarks>The window calls it when the Element under the mouse changes, and only when the shape differs from the last one. A window with no cursor ignores it, which is the default.</remarks>
    /// <param name="shape">The shape.</param>
    public void SetCursor(Input.CursorShape shape)
    {
    }

    /// <summary>Changes the size of the client area.</summary>
    /// <param name="size">The new client size, in physical pixels.</param>
    public void Resize(PixelSize size);

    /// <summary>Closes the window, which then calls <see cref="IPlatformWindowEvents.OnClosed"/>.</summary>
    public void Close();
}
