namespace Gooey.Rendering;

/// <summary>A GPU backend that can read back the pixels of the last frame it rendered, as backends that render offscreen for tests do.</summary>
/// <remarks>
/// <para>
/// A backend renders offscreen when a window hands it a <see cref="Platform.NativeSurfaceKind.None"/> surface, such as
/// the windows of a headless platform. Call <see cref="CaptureLastFrame"/> after the window's render thread has
/// presented the frame, for example after <see cref="Window.Flush"/>.
/// </para>
/// </remarks>
public interface IFrameCapture
{
    /// <summary>Copies the pixels of the last frame the backend rendered offscreen.</summary>
    /// <returns>A copy of the frame's pixels.</returns>
    /// <exception cref="InvalidOperationException">The backend has not rendered an offscreen frame yet.</exception>
    public FrameImage CaptureLastFrame();
}
