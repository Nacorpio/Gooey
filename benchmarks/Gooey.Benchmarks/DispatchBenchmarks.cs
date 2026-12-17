using BenchmarkDotNet.Attributes;
using Gooey.Input;
using Gooey.Testing;

namespace Gooey.Benchmarks;

/// <summary>Benchmarks routing a pointer report through the Interceptors and Behaviors of a dense tree of 5,000 nested, clipped Elements (ADR-0012).</summary>
/// <remarks>
/// <para>
/// The root and every panel and group has an Interceptor, and every group and every fourth leaf has a Behavior, none of
/// which handles the event, so a report crosses the whole route from the root to the leaf under the pointer and back. One
/// run sends 64 reports, over the probe points of <see cref="DenseInputTree.Probes"/>, so the route changes with them.
/// </para>
/// </remarks>
[MemoryDiagnoser]
public class DispatchBenchmarks
{
    /// <summary>The tree.</summary>
    private DenseInputTree? _tree;

    /// <summary>The window of the tree.</summary>
    private BenchmarkScene? _scene;

    /// <summary>The handlers' tally.</summary>
    private readonly Tally _tally = new();

    /// <summary>Opens the window, shows the tree, attaches the handlers and presents the frame hit testing reads.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _tree = new DenseInputTree();
        _scene = new BenchmarkScene(DenseInputTree.WindowSize);
        var root = _tree.Mount(_scene.Window);
        root.Intercept<PointerInput>(_tally.Intercept);
        foreach (var panel in _tree.Panels)
            panel.Intercept<PointerInput>(_tally.Intercept);

        foreach (var group in _tree.Groups)
        {
            group.Intercept<PointerInput>(_tally.Intercept);
            group.AddBehavior(new CountsPointer(_tally));
        }

        for (var i = 0; i < _tree.Leaves.Count; i += 4)
            _tree.Leaves[i].AddBehavior(new CountsPointer(_tally));

        _scene.RenderFrame();
        Move();
    }

    /// <summary>Closes the window.</summary>
    [GlobalCleanup]
    public void Cleanup() => _scene?.Dispose();

    /// <summary>Sends a pointer move to every probe point of the tree.</summary>
    [Benchmark]
    public void Move()
    {
        var scene = _scene!;
        var probes = _tree!.Probes;
        for (var i = 0; i < probes.Count; i++)
            scene.SendPointer(PointerEventKind.Move, probes[i]);
    }

    /// <summary>The number of handler calls.</summary>
    private sealed class Tally
    {
        /// <summary>Gets the number of calls.</summary>
        public long Calls { get; private set; }

        /// <summary>Counts a call.</summary>
        public void Count() => Calls++;

        /// <summary>An Interceptor that counts the report and lets it continue.</summary>
        /// <param name="pointer">The report.</param>
        /// <param name="context">The route.</param>
        public void Intercept(in PointerInput pointer, ref InputContext context) => Count();
    }

    /// <summary>A Behavior that counts the pointer reports it sees and lets them bubble.</summary>
    /// <param name="tally">The tally.</param>
    private sealed class CountsPointer(Tally tally) : PointerBehavior
    {
        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context) => tally.Count();
    }
}
