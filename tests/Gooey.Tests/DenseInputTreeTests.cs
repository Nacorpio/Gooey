using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that the dense tree of the hit-test and dispatch benchmarks has the Elements it claims and hits what its probes are meant to hit.</summary>
public sealed class DenseInputTreeTests
{
    /// <summary>Checks the number of Elements.</summary>
    [Test]
    public async Task The_tree_holds_5000_elements()
    {
        var tree = new DenseInputTree();
        using var scene = new FakeFontScene(new RecordingGpuBackend(), size: DenseInputTree.WindowSize);

        tree.Mount(scene.Window);

        await Assert.That(1 + tree.Panels.Count + tree.Groups.Count + tree.Leaves.Count).IsEqualTo(DenseInputTree.Count);
        await Assert.That(tree.Panels.All(static panel => panel.Overflow == Overflow.Clip) && tree.Groups.All(static group => group.Overflow == Overflow.Clip)).IsTrue();
    }

    /// <summary>Checks that the probes hit leaves, the panel below the clipped-away part of a leaf, and nothing over the margin.</summary>
    [Test]
    public async Task The_probes_hit_leaves_the_panel_below_a_clipped_leaf_and_nothing()
    {
        var tree = new DenseInputTree();
        using var scene = new FakeFontScene(new RecordingGpuBackend(), size: DenseInputTree.WindowSize);
        var root = tree.Mount(scene.Window);
        scene.RenderFrames();
        var leaves = tree.Leaves.Select(static leaf => leaf.Id).ToHashSet();
        var panels = tree.Panels.Select(static panel => panel.Id).ToHashSet();

        var hits = tree.Probes.Select(probe => scene.Window.HitTest(probe)?.Id).ToArray();

        await Assert.That(hits.Where((_, index) => index % 8 != 7 && index % 4 != 3).All(id => id is { } hit && leaves.Contains(hit))).IsTrue();
        await Assert.That(hits.Where((_, index) => index % 8 != 7 && index % 4 == 3).All(id => id is { } hit && panels.Contains(hit))).IsTrue();
        await Assert.That(hits.Where((_, index) => index % 8 == 7).All(id => id == root.Id)).IsTrue();
    }
}
