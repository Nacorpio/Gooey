namespace Gooey.Platform;

/// <summary>The operating system services Gooey needs: windows, fonts, picture decoding and the message loop of the UI thread.</summary>
/// <remarks>
/// <para>
/// Each operating system implements this interface in its own package, such as <c>Gooey.Platform.Windows</c>, so the
/// core contains no platform code (ADR-0016, ADR-0021). The thread that creates the first window and runs the
/// message loop is the UI thread.
/// </para>
/// <para>
/// A platform calls a window's <see cref="IPlatformWindowEvents"/> only on the UI thread, from inside
/// <see cref="Run"/> or <see cref="DispatchPending"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var platform = new Win32Platform();
/// using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(800, 600)));
/// platform.Run();
/// </code>
/// </example>
public interface IPlatform
{
    /// <summary>Gets the fonts of the operating system and the shaper that Text Elements are shaped with.</summary>
    public IFontSystem Fonts { get; }

    /// <summary>Gets the decoder of encoded picture files, which every window of the platform provides in its Environment.</summary>
    public IPictureDecoder PictureDecoder { get; }

    /// <summary>Gets the time source that Animation Clocks read, and that the windows of this platform measure their delays on. The default is <see cref="TimeProvider.System"/>.</summary>
    public TimeProvider Time => TimeProvider.System;

    /// <summary>Gets the double click time, the drag distance and the other thresholds of gestures, which every window of the platform provides in its Environment. The default is <see cref="Input.GestureSettings.Default"/>.</summary>
    public Input.IGestureSettings Gestures => Input.GestureSettings.Default;

    /// <summary>Creates a hidden window on the calling thread.</summary>
    /// <param name="options">The title and client size of the window.</param>
    /// <param name="events">The receiver of the window's events.</param>
    /// <returns>The new window.</returns>
    public IPlatformWindow CreateWindow(WindowOptions options, IPlatformWindowEvents events);

    /// <summary>Runs the message loop until every window has closed.</summary>
    public void Run();

    /// <summary>Handles the messages that are waiting, without waiting for more.</summary>
    /// <returns><see langword="true"/> while at least one window is open.</returns>
    public bool DispatchPending();

    /// <summary>Blocks the UI thread until a handle is signaled, while still handling the messages that other threads send to its windows.</summary>
    /// <remarks>
    /// <para>
    /// A GPU API may send messages to a window from the render thread, for example when a swap chain is resized or
    /// released, so the UI thread must keep handling them whenever it waits for the render thread. Posted messages
    /// and input are not handled during the wait.
    /// </para>
    /// </remarks>
    /// <param name="handle">The handle to wait for.</param>
    public void Wait(WaitHandle handle);
}
