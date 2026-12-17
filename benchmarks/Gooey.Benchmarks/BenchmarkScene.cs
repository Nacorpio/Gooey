using Gooey.Platform;
using Gooey.Testing;

namespace Gooey.Benchmarks;

/// <summary>A window over the fonts of <see cref="BenchmarkFonts"/> and a backend that draws nothing, whose frames a benchmark runs by hand.</summary>
public sealed class BenchmarkScene : IDisposable
{
    /// <summary>The platform of the window, whose frames run on the calling thread.</summary>
    private readonly HeadlessPlatform _platform = new() { Fonts = BenchmarkFonts.Shared, PictureDecoder = new NoPictures() };

    /// <summary>Opens a window.</summary>
    /// <param name="size">The size of the window, in physical pixels.</param>
    /// <param name="environment">The values the window provides to every Component, or <see langword="null"/> for none.</param>
    public BenchmarkScene(PixelSize size, EnvironmentValues? environment = null) =>
        Window = new Window(_platform, new NoGpuBackend(), new WindowOptions("Benchmark", size) { Environment = environment ?? EnvironmentValues.Empty });

    /// <summary>Gets the font of the Texts of the benchmarks.</summary>
    public static Font Font { get; } = new(BenchmarkFonts.Family, 10f);

    /// <summary>Gets the window.</summary>
    public Window Window { get; }

    /// <summary>Runs the frame that was requested and waits until it is presented.</summary>
    public void RenderFrame()
    {
        _platform.RunPendingFrames();
        Window.Flush();
    }

    /// <inheritdoc cref="HeadlessPlatform.SendPointer"/>
    public void SendPointer(Gooey.Input.PointerEventKind kind, Point position) => _platform.SendPointer(kind, position);

    /// <inheritdoc/>
    public void Dispose() => Window.Dispose();

    /// <summary>A decoder for the benchmarks, which show no pictures.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("The benchmarks decode no pictures.");
    }
}
