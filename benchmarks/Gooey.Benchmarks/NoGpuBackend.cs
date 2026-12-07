using Gooey.Platform;
using Gooey.Rendering;

namespace Gooey.Benchmarks;

/// <summary>A GPU backend that draws nothing and keeps nothing, so that a benchmark measures the frame and not what a backend does with it.</summary>
public sealed class NoGpuBackend : IGpuBackend
{
    /// <inheritdoc/>
    public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size) => new NoSurface();

    /// <summary>A surface that ignores every frame.</summary>
    private sealed class NoSurface : IGpuSurface
    {
        /// <inheritdoc/>
        public void WaitUntilReady()
        {
        }

        /// <inheritdoc/>
        public void Render(in FramePacket packet)
        {
        }

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }
}
