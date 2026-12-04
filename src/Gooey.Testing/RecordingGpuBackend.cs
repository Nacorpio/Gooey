using Gooey.Platform;
using Gooey.Rendering;

namespace Gooey.Testing;

/// <summary>A GPU backend that draws no pixels and records the frame packet of every frame instead, so tests can assert on exactly what was drawn.</summary>
/// <remarks>
/// <para>
/// Every surface the backend creates appends to the same <see cref="Frames"/>, in the order the render thread
/// presented them. A frame packet is immutable, so each record is the complete draw list of its frame, with
/// the <see cref="FramePacket.Damage"/> a drawing backend would redraw.
/// </para>
/// <para>
/// The list grows as frames are recorded, so the Frame Timeline shows render thread allocations when it does. Use the
/// Direct3D 12 backend on WARP to measure allocations.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var gpu = new RecordingGpuBackend();
/// using var headless = new HeadlessWindow(gpu, new PixelSize(320, 200));
/// headless.Window.Background = Color.Black;
/// headless.RenderFrames();
/// Debug.Assert(gpu.LastFrame.ClearColor == Color.Black);
/// </code>
/// </example>
public sealed class RecordingGpuBackend : IGpuBackend
{
    /// <summary>Guards <see cref="_frames"/>, which the render thread writes and a test reads.</summary>
    private readonly Lock _gate = new();

    /// <summary>The frames recorded so far.</summary>
    private readonly List<FramePacket> _frames = [];

    /// <summary>Gets a copy of the frames recorded so far, oldest first.</summary>
    public IReadOnlyList<FramePacket> Frames
    {
        get
        {
            lock (_gate)
                return [.. _frames];
        }
    }

    /// <summary>Gets the frame recorded last.</summary>
    /// <exception cref="InvalidOperationException">No frame was recorded yet.</exception>
    public FramePacket LastFrame
    {
        get
        {
            lock (_gate)
            {
                if (_frames.Count == 0)
                    throw new InvalidOperationException("No frame was recorded yet.");

                return _frames[^1];
            }
        }
    }

    /// <inheritdoc/>
    public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size) => new RecordingSurface(this);

    /// <summary>Records a presented frame, with a copy of its draw lists and Damage, which the window reuses after the frame.</summary>
    /// <param name="packet">The frame.</param>
    private void Record(in FramePacket packet)
    {
        var copy = packet with
        {
            Quads = packet.Quads.ToArray(),
            GlyphRuns = packet.GlyphRuns.ToArray(),
            Glyphs = packet.Glyphs.ToArray(),
            Damage = packet.Damage.ToArray(),
        };

        lock (_gate)
            _frames.Add(copy);
    }

    /// <summary>A surface of <see cref="RecordingGpuBackend"/>, which records each frame it renders.</summary>
    /// <param name="owner">The backend that keeps the frames.</param>
    private sealed class RecordingSurface(RecordingGpuBackend owner) : IGpuSurface
    {
        /// <inheritdoc/>
        public void WaitUntilReady()
        {
        }

        /// <inheritdoc/>
        public void Render(in FramePacket packet) => owner.Record(packet);

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }
}
