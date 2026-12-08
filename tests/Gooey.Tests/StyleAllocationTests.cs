using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that restyling 5,000 stateful Boxes in two Style Variants allocates nothing once the tables of the Themes exist (ADR-0005).</summary>
[NotInParallel]
public sealed class StyleAllocationTests
{
    /// <summary>Checks that a state change of every Box allocates nothing.</summary>
    [Test]
    public async Task A_state_change_of_five_thousand_boxes_allocates_nothing()
    {
        using var scene = Open(out var grid);
        grid.SetState(InteractionState.Hover);
        grid.SetState(InteractionState.Pressed);
        grid.SetState(InteractionState.Idle);

        var bytes = Allocated(() =>
        {
            grid.SetState(InteractionState.Hover);
            grid.SetState(InteractionState.Pressed);
            grid.SetState(InteractionState.Idle);
        });

        await Assert.That(bytes).IsEqualTo(0L);
    }

    /// <summary>Checks that moving every Box to the other Style Variant allocates nothing.</summary>
    [Test]
    public async Task A_style_variant_change_of_five_thousand_boxes_allocates_nothing()
    {
        using var scene = Open(out var grid);
        grid.SetVariants(true);
        grid.SetVariants(false);

        var bytes = Allocated(() =>
        {
            grid.SetVariants(true);
            grid.SetVariants(false);
        });

        await Assert.That(bytes).IsEqualTo(0L);
    }

    /// <summary>Checks that switching the Theme Variant and the Theme allocates nothing once their tables exist.</summary>
    [Test]
    public async Task Switching_the_theme_variant_and_the_theme_of_five_thousand_boxes_allocates_nothing()
    {
        using var scene = Open(out var grid);
        grid.CurrentVariant.Value = ThemeVariant.Dark;
        grid.CurrentVariant.Value = ThemeVariant.Light;
        grid.CurrentTheme.Value = grid.Rounded;
        grid.CurrentTheme.Value = grid.Light;

        var bytes = Allocated(() =>
        {
            grid.CurrentVariant.Value = ThemeVariant.Dark;
            grid.CurrentVariant.Value = ThemeVariant.Light;
            grid.CurrentTheme.Value = grid.Rounded;
            grid.CurrentTheme.Value = grid.Light;
        });

        await Assert.That(bytes).IsEqualTo(0L);
    }

    /// <summary>Checks that the window presents each of those changes as a frame whose Boxes carry the new fills.</summary>
    [Test]
    public async Task The_restyled_boxes_are_drawn_with_their_new_fills()
    {
        var gpu = new RecordingGpuBackend();
        var grid = new StyleGrid();
        using var scene = new FakeFontScene(gpu, grid.Environment);
        grid.Mount(scene.Window);
        scene.RenderFrames();
        var idle = FirstFill(gpu, 1);
        var danger = FirstFill(gpu, 2);

        grid.SetState(InteractionState.Hover);
        scene.RenderFrames();
        var hovered = FirstFill(gpu, 1);
        grid.CurrentVariant.Value = ThemeVariant.Dark;
        scene.RenderFrames();

        await Assert.That(hovered).IsNotEqualTo(idle);
        await Assert.That(danger).IsNotEqualTo(idle);
        await Assert.That(FirstFill(gpu, 1)).IsNotEqualTo(hovered);
    }

    /// <summary>Helper: opens a scene with a grid that is mounted and has presented its first frames.</summary>
    /// <param name="grid">The grid.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(out StyleGrid grid)
    {
        grid = new StyleGrid();
        var scene = new FakeFontScene(new RecordingGpuBackend(), grid.Environment);
        grid.Mount(scene.Window);
        scene.RenderFrames();

        return scene;
    }

    /// <summary>Helper: measures the bytes the UI thread allocates while an action runs.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The bytes.</returns>
    private static long Allocated(Action action)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Helper: the fill of the quad at a position of the last frame.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <param name="index">The position, where <c>0</c> is the root Box.</param>
    /// <returns>The color.</returns>
    private static Color FirstFill(RecordingGpuBackend gpu, int index) => gpu.LastFrame.Quads.ToArray()[index].Color;
}
