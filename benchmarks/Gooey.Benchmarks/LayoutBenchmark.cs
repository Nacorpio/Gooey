using BenchmarkDotNet.Attributes;

namespace Gooey.Benchmarks;

/// <summary>The base of the layout benchmarks: a dense tree, and a frame that lays it out again.</summary>
/// <remarks>
/// <para>A frame is the smallest unit the public API can run, so a measurement is the layout of the tree plus what the frame does around it: placing the Elements, building the draw list and handing it to a backend that ignores it.</para>
/// <para>Every benchmark class reports time and allocations. A frame that lays out a tree it laid out before allocates nothing (ADR-0012), which the baselines of <c>eng/performance-baselines.json</c> hold it to.</para>
/// </remarks>
[MemoryDiagnoser]
public abstract class LayoutBenchmark
{
    /// <summary>The number of frames that run before a benchmark is measured, so that the buffers have grown to the size of the tree.</summary>
    private const int WarmUpFrames = 4;

    /// <summary>The scene.</summary>
    private BenchmarkScene? _scene;

    /// <summary>The Element whose layout is invalidated.</summary>
    private Element _subject;

    /// <summary>Gets the size of the window, in physical pixels. The default is 1920 by 1080.</summary>
    protected virtual PixelSize WindowSize => new(1920, 1080);

    /// <summary>Gets the scene.</summary>
    protected BenchmarkScene Scene => _scene ?? throw new InvalidOperationException("The benchmark was not set up.");

    /// <summary>Builds the tree and runs it through the first frames.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _scene = new BenchmarkScene(WindowSize);
        _subject = Build(Scene.Window);
        for (var i = 0; i < WarmUpFrames; i++)
            Relayout();
    }

    /// <summary>Closes the window.</summary>
    [GlobalCleanup]
    public void Cleanup() => _scene?.Dispose();

    /// <summary>Lays out the tree again and runs the frame.</summary>
    [Benchmark]
    public void Relayout()
    {
        _subject.InvalidateLayout();
        Scene.RenderFrame();
    }

    /// <summary>Builds the tree.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The Element whose layout a benchmark invalidates.</returns>
    protected abstract Element Build(Window window);
}
