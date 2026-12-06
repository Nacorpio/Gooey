using Gooey;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>A window of 400 by 400 pixels over a recording backend and fake fonts, which the tests of clipping and scrolling draw into.</summary>
internal sealed class OverflowScene : IDisposable
{
    /// <summary>The platform of the window.</summary>
    private readonly HeadlessPlatform _platform;

    /// <summary>Opens a window of 400 by 400 pixels.</summary>
    public OverflowScene()
    {
        _platform = new HeadlessPlatform { Fonts = new FakeFontSystem().Install("Latin", static c => c is >= 0x20 and < 0x7F, 500, 800, -200), PictureDecoder = new NoPictures() };
        Window = new Window(_platform, Gpu, new WindowOptions("Overflow", new PixelSize(400, 400)));
    }

    /// <summary>Gets the recording backend.</summary>
    public RecordingGpuBackend Gpu { get; } = new();

    /// <summary>Gets the window.</summary>
    public Window Window { get; }

    /// <summary>Runs the requested frame and waits until it is presented.</summary>
    public void RenderFrames()
    {
        _platform.RunPendingFrames();
        Window.Flush();
    }

    /// <summary>Gets the quads of the last frame.</summary>
    /// <returns>A copy of them, back to front.</returns>
    public Quad[] Quads() => Gpu.LastFrame.Quads.ToArray();

    /// <summary>Gets the clip regions of the last frame.</summary>
    /// <returns>A copy of them.</returns>
    public ClipRegion[] Clips() => Gpu.LastFrame.Clips.ToArray();

    /// <summary>Gets the rectangle of the clip a quad is drawn through.</summary>
    /// <param name="quad">A quad of the last frame.</param>
    /// <returns>The rectangle, or <see langword="null"/> when the quad is not clipped.</returns>
    public ClipRegion? ClipOf(in Quad quad) => quad.Clip == 0 ? null : Gpu.LastFrame.Clips.Span[quad.Clip - 1];

    /// <summary>Gets the rectangles the quads of a color are drawn at in the last frame.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The rectangles, back to front.</returns>
    public Rect[] BoundsOf(Color color) => [.. Gpu.LastFrame.Quads.ToArray().Where(quad => quad.Color.Equals(color)).Select(static quad => quad.Bounds)];

    /// <inheritdoc/>
    public void Dispose() => Window.Dispose();

    /// <summary>A decoder for platforms without one, which these tests do not need.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("These tests decode no pictures.");
    }
}
