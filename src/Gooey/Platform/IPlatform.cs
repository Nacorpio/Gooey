namespace Gooey.Platform;

/// <summary>The operating system services Gooey needs: windows and the message loop of the UI thread.</summary>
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
}
