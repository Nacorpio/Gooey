using BenchmarkDotNet.Attributes;
using Gooey.Testing;

namespace Gooey.Benchmarks;

/// <summary>Benchmarks hit testing in a dense tree of 5,000 nested, clipped Elements (ADR-0012).</summary>
/// <remarks>
/// <para>
/// One run tests the 64 points of <see cref="DenseInputTree.Probes"/>, which hit leaves, fall on the clipped-away part of
/// a leaf or fall on nothing, so the time of a run is that of 64 hit tests. Hit testing walks arrays and allocates nothing.
/// </para>
/// </remarks>
[MemoryDiagnoser]
public class HitTestBenchmarks
{
    /// <summary>The tree.</summary>
    private DenseInputTree? _tree;

    /// <summary>The window of the tree.</summary>
    private BenchmarkScene? _scene;

    /// <summary>The number of points that hit an Element in the last run, which keeps the work from being removed.</summary>
    private int _hits;

    /// <summary>Opens the window, shows the tree and presents the frame hit testing reads.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _tree = new DenseInputTree();
        _scene = new BenchmarkScene(DenseInputTree.WindowSize);
        _tree.Mount(_scene.Window);
        _scene.RenderFrame();
        HitTest();
    }

    /// <summary>Closes the window.</summary>
    [GlobalCleanup]
    public void Cleanup() => _scene?.Dispose();

    /// <summary>Hit tests every probe point of the tree.</summary>
    [Benchmark]
    public void HitTest()
    {
        var window = _scene!.Window;
        var probes = _tree!.Probes;
        var hits = 0;
        for (var i = 0; i < probes.Count; i++)
        {
            if (window.HitTest(probes[i]) is not null)
                hits++;
        }

        _hits = hits;
    }
}
