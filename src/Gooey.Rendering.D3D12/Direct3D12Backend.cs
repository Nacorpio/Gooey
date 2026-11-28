using System.Runtime.Versioning;
using Gooey.Platform;

[assembly: SupportedOSPlatform("windows10.0.19045")]

namespace Gooey.Rendering.D3D12;

/// <summary>The Direct3D 12 GPU backend, which presents through a flip-model swap chain paced by its waitable object.</summary>
/// <remarks>
/// <para>
/// Each surface uses the first hardware adapter that supports Direct3D 12, or the WARP software adapter when there is
/// none. Surfaces are created, used and disposed on their window's render thread (ADR-0024).
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var platform = new Win32Platform();
/// using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(800, 600)));
/// platform.Run();
/// </code>
/// </example>
public sealed class Direct3D12Backend : IGpuBackend
{
    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="surface"/> is not a Win32 window.</exception>
    public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size)
    {
        if (surface.Kind != NativeSurfaceKind.Win32Window)
            throw new ArgumentException("Direct3D 12 presents only into Win32 windows.", nameof(surface));

        return new Direct3D12Surface(surface.Handle, size);
    }
}
