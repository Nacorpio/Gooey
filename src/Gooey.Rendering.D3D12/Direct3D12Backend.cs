using System.Runtime.Versioning;
using Gooey.Platform;

[assembly: SupportedOSPlatform("windows10.0.19045")]

namespace Gooey.Rendering.D3D12;

/// <summary>The Direct3D 12 GPU backend, which presents through a flip-model swap chain paced by its waitable object.</summary>
/// <remarks>
/// <para>
/// Each surface uses the first hardware adapter that supports Direct3D 12, or the WARP software adapter when there is
/// none or when <see cref="UseWarp"/> is set. Surfaces are created, used and disposed on their window's render thread
/// (ADR-0024).
/// </para>
/// <para>
/// A window without a native surface, such as a headless window in a test, renders into an offscreen texture instead
/// of a swap chain. <see cref="CaptureLastFrame"/> reads back the last frame of the offscreen surface created last.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var platform = new Win32Platform();
/// using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(800, 600)));
/// platform.Run();
/// </code>
/// </example>
public sealed class Direct3D12Backend : IGpuBackend, IFrameCapture
{
    /// <summary>The offscreen surface created last, or <see langword="null"/> before one was created.</summary>
    private volatile Direct3D12OffscreenSurface? _offscreen;

    /// <summary>Gets or sets whether surfaces use the WARP software adapter even when a hardware adapter exists, so frames render the same on every machine. The default is <see langword="false"/>.</summary>
    public bool UseWarp { get; init; }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="surface"/> is neither a Win32 window nor <see cref="NativeSurfaceKind.None"/>.</exception>
    public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size)
    {
        switch (surface.Kind)
        {
            case NativeSurfaceKind.Win32Window:
                return new Direct3D12Surface(surface.Handle, size, UseWarp);
            case NativeSurfaceKind.None:
                var offscreen = new Direct3D12OffscreenSurface(size, UseWarp);
                _offscreen = offscreen;

                return offscreen;
            default:
                throw new ArgumentException("Direct3D 12 presents only into Win32 windows or offscreen.", nameof(surface));
        }
    }

    /// <inheritdoc/>
    public FrameImage CaptureLastFrame() =>
        (_offscreen ?? throw new InvalidOperationException("The backend has not created an offscreen surface yet.")).Capture();
}
