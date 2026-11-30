using Gooey;
using Gooey.Platform;
using Gooey.Rendering;

/// <summary>A GPU backend for tests that keeps the last frame packet each surface rendered, and the threads it was called on.</summary>
public sealed class FakeGpuBackend : IGpuBackend
{
    /// <summary>Gets the surface created last, or <see langword="null"/> before the render thread created one.</summary>
    public FakeGpuSurface? Surface { get; private set; }

    /// <summary>Gets the number of times a window asked the backend to prepare.</summary>
    public int Prepares { get; private set; }

    /// <summary>Gets the managed ID of the thread that asked the backend to prepare last, or <c>0</c> before any did.</summary>
    public int PreparingThreadId { get; private set; }

    /// <summary>Gets whether the backend was asked to prepare before it created its first surface.</summary>
    public bool PreparedBeforeSurface { get; private set; }

    /// <inheritdoc/>
    public void Prepare()
    {
        Prepares++;
        PreparingThreadId = Environment.CurrentManagedThreadId;
        PreparedBeforeSurface |= Surface is null;
    }

    /// <inheritdoc/>
    public IGpuSurface CreateSurface(NativeSurface surface, PixelSize size)
    {
        Surface = new FakeGpuSurface(size, Environment.CurrentManagedThreadId);

        return Surface;
    }
}

/// <summary>A surface of <see cref="FakeGpuBackend"/>, which draws nothing.</summary>
/// <param name="size">The initial size.</param>
/// <param name="creatingThreadId">The managed ID of the thread that created the surface.</param>
public sealed class FakeGpuSurface(PixelSize size, int creatingThreadId) : IGpuSurface
{
    /// <summary>Gets the managed ID of the thread that created the surface.</summary>
    public int CreatingThreadId { get; } = creatingThreadId;

    /// <summary>Gets the managed ID of the thread that rendered last, or <c>0</c> before the first frame.</summary>
    public int RenderingThreadId { get; private set; }

    /// <summary>Gets the managed ID of the thread that disposed the surface, or <c>0</c> while it is alive.</summary>
    public int DisposingThreadId { get; private set; }

    /// <summary>Gets the size of the swap chain.</summary>
    public PixelSize Size { get; private set; } = size;

    /// <summary>Gets the number of times the surface resized its swap chain.</summary>
    public int Resizes { get; private set; }

    /// <summary>Gets the number of times the surface waited until it was ready for a frame.</summary>
    public int Waits { get; private set; }

    /// <summary>Gets the last frame packet the surface rendered.</summary>
    public FramePacket LastPacket { get; private set; }

    /// <inheritdoc/>
    public void WaitUntilReady() => Waits++;

    /// <inheritdoc/>
    public void Render(in FramePacket packet)
    {
        if (packet.Size != Size)
        {
            Size = packet.Size;
            Resizes++;
        }

        RenderingThreadId = Environment.CurrentManagedThreadId;
        LastPacket = packet;
    }

    /// <inheritdoc/>
    public void Dispose() => DisposingThreadId = Environment.CurrentManagedThreadId;
}
