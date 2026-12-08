using Gooey.Input;

namespace Gooey.Platform;

/// <summary>Receives the events of an <see cref="IPlatformWindow"/>, on the UI thread.</summary>
public interface IPlatformWindowEvents
{
    /// <summary>Called when the client area changed size, whether by the user or by <see cref="IPlatformWindow.Resize"/>.</summary>
    /// <param name="size">The new client size, in physical pixels.</param>
    public void OnResized(PixelSize size);

    /// <summary>Called once after one or more calls to <see cref="IPlatformWindow.RequestFrame"/>, and when the time of <see cref="IPlatformWindow.RequestFrameAfter"/> has passed.</summary>
    public void OnFrameRequested();

    /// <summary>Called when the user gave the window an input, such as a pointer move or press.</summary>
    /// <param name="input">The Input Event, with positions in physical pixels from the top-left corner of the client area.</param>
    public void OnInput(in InputEvent input);

    /// <summary>Called when the window became the active window, or stopped being it, whether by the user or by the system.</summary>
    /// <param name="isActive"><see langword="true"/> when the window is the active window now.</param>
    public void OnActivationChanged(bool isActive);

    /// <summary>Called when the window has closed, while its native surface still exists.</summary>
    public void OnClosed();
}
