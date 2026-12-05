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
    /// <summary>Guards <see cref="_prepared"/>.</summary>
    private readonly Lock _gate = new();

    /// <summary>The offscreen surface created last, or <see langword="null"/> before one was created.</summary>
    private volatile Direct3D12OffscreenSurface? _offscreen;

    /// <summary>The device being created for the next surface, or <see langword="null"/> when none is. Guarded by <see cref="_gate"/>.</summary>
    private Task<Direct3D12Device>? _prepared;

    /// <summary>Gets or sets whether surfaces use the WARP software adapter even when a hardware adapter exists, so frames render the same on every machine. The default is <see langword="false"/>.</summary>
    public bool UseWarp { get; init; }

    /// <summary>Gets or sets the Strategy that picks the glyphs that leave a surface's Glyph Atlas when it is full. The default is <see cref="LeastRecentGlyphEvictionStrategy.Default"/>.</summary>
    public IGlyphEvictionStrategy GlyphEviction { get; init; } = LeastRecentGlyphEvictionStrategy.Default;

    /// <inheritdoc/>
    /// <remarks>
    /// <para>
    /// Creates the device and its queue on a thread-pool thread, and compiles the shaders on another, while the caller
    /// goes on to create its window. The next surface takes the device over. A failure is thrown by
    /// <see cref="CreateSurface"/>.
    /// </para>
    /// <para>
    /// A prepared device that no surface takes, because the window failed to open, stays alive until the process ends.
    /// </para>
    /// </remarks>
    public void Prepare()
    {
        lock (_gate)
        {
            if (_prepared is not null)
                return;

            var useWarp = UseWarp;
            _prepared = Task.Run(() => new Direct3D12Device(useWarp));
        }

        _ = Task.Run(static () =>
        {
            try
            {
                QuadRenderer.CompileShaders();
                GlyphRenderer.CompileShaders();
                ImageRenderer.CompileShaders();
            }
            catch (InvalidOperationException)
            {
                // The compile is tried again when a surface creates its renderers, which reports the failure there.
            }
        });
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="surface"/> is neither a Win32 window nor <see cref="NativeSurfaceKind.None"/>.</exception>
    public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size)
    {
        switch (surface.Kind)
        {
            case NativeSurfaceKind.Win32Window:
                return new Direct3D12Surface(TakeDevice(), surface.Handle, size, GlyphEviction);
            case NativeSurfaceKind.None:
                var offscreen = new Direct3D12OffscreenSurface(TakeDevice(), size, GlyphEviction);
                _offscreen = offscreen;

                return offscreen;
            default:
                throw new ArgumentException("Direct3D 12 presents only into Win32 windows or offscreen.", nameof(surface));
        }
    }

    /// <summary>Takes the device that <see cref="Prepare"/> started, waiting for it if needed, or creates one when none was prepared.</summary>
    /// <returns>The device, which the caller takes over.</returns>
    private Direct3D12Device TakeDevice()
    {
        Task<Direct3D12Device>? prepared;
        lock (_gate)
        {
            prepared = _prepared;
            _prepared = null;
        }

        return prepared is null ? new Direct3D12Device(UseWarp) : prepared.GetAwaiter().GetResult();
    }

    /// <inheritdoc/>
    public FrameImage CaptureLastFrame() =>
        (_offscreen ?? throw new InvalidOperationException("The backend has not created an offscreen surface yet.")).Capture();
}
