using Gooey.Platform;

namespace Gooey.Rendering;

/// <summary>A GPU API that Gooey renders through, such as Direct3D 12.</summary>
/// <remarks>
/// <para>
/// Each GPU API implements this interface in its own package, such as <c>Gooey.Rendering.D3D12</c>, so the core
/// contains no GPU code (ADR-0016, ADR-0021).
/// </para>
/// <para>
/// A window calls <see cref="CreateSurface"/> on its render thread, and uses and disposes the surface only there, so
/// the UI thread never touches GPU objects (ADR-0024).
/// </para>
/// </remarks>
public interface IGpuBackend
{
    /// <summary>Starts creating, on other threads, what the next surface needs, so creating it takes less time.</summary>
    /// <remarks>
    /// <para>
    /// A window calls this on its UI thread before it creates its operating system window, so the GPU driver loads
    /// while the window is created. Calling it again before a surface takes the prepared objects does nothing. The
    /// default implementation does nothing.
    /// </para>
    /// </remarks>
    public void Prepare()
    {
    }

    /// <summary>Creates a surface that presents into a native window.</summary>
    /// <param name="surface">The native object to present into.</param>
    /// <param name="size">The initial size of the swap chain, in physical pixels.</param>
    /// <returns>The new surface.</returns>
    public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size);
}
