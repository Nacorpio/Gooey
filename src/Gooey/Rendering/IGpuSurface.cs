namespace Gooey.Rendering;

/// <summary>A swap chain and what it needs to record and present frames, used only on a window's render thread.</summary>
public interface IGpuSurface : IDisposable
{
    /// <summary>Waits until the surface can take another frame without queuing behind the display, such as on a waitable swap chain (ADR-0007).</summary>
    public void WaitUntilReady();

    /// <summary>Records the commands for a frame packet and presents them, resizing the swap chain first if the packet's size differs.</summary>
    /// <param name="packet">The frame to draw.</param>
    public void Render(in FramePacket packet);

    /// <summary>Gets what the surface holds of the pictures that Images show, and what the last <see cref="Render"/> uploaded of them. The default is all zeros, for a surface that uploads nothing.</summary>
    public PictureStatistics Pictures => default;
}
