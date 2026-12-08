using BenchmarkDotNet.Attributes;
using Gooey.Testing;

namespace Gooey.Benchmarks;

/// <summary>Measures resolving a Theme into Style tables and restyling 5,000 stateful Boxes in two Style Variants, each as one frame (ADR-0005, ADR-0012).</summary>
/// <remarks>
/// <para>
/// Each restyling benchmark changes every Box and runs the frame that presents the change, then changes it back in the next
/// run, so the tables of the Themes exist and a steady run allocates nothing. <see cref="ResolveTheme"/> builds a new Theme
/// and the Style tables of a Part for it, which allocates by nature.
/// </para>
/// </remarks>
[MemoryDiagnoser]
public class StyleBenchmarks
{
    /// <summary>The grid of Boxes.</summary>
    private StyleGrid? _grid;

    /// <summary>The window of the grid.</summary>
    private BenchmarkScene? _scene;

    /// <summary>Whether the next state change hovers the Boxes.</summary>
    private bool _hover = true;

    /// <summary>Whether the next Style Variant change swaps the Boxes.</summary>
    private bool _swap = true;

    /// <summary>Whether the next switch gives the dark Theme Variant.</summary>
    private bool _dark = true;

    /// <summary>Opens the window and shows the Boxes, and warms every table the benchmarks use.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _grid = new StyleGrid();
        _scene = new BenchmarkScene(StyleGrid.WindowSize, _grid.Environment);
        _grid.Mount(_scene.Window);
        for (var i = 0; i < 4; i++)
        {
            ChangeState();
            ChangeStyleVariant();
            SwitchThemeVariant();
        }
    }

    /// <summary>Closes the window.</summary>
    [GlobalCleanup]
    public void Cleanup() => _scene?.Dispose();

    /// <summary>Makes a Theme that inherits from the Theme of the grid, and resolves the Style tables of the Part for it in both Style Variants and Theme Variants.</summary>
    /// <returns>The tables of one state, so the work is not removed.</returns>
    [Benchmark]
    [Allocates]
    public ResolvedStyle ResolveTheme()
    {
        var grid = _grid!;
        var theme = grid.Light.Derive();
        var fill = grid.Part.Resolve(theme, ThemeVariant.Light)[InteractionState.Idle];
        grid.Part.Resolve(theme, ThemeVariant.Dark);
        grid.Part.Resolve(theme, ThemeVariant.Light, StyleGrid.Danger);
        grid.Part.Resolve(theme, ThemeVariant.Dark, StyleGrid.Danger);

        return fill;
    }

    /// <summary>Hovers or releases every Box, and runs the frame.</summary>
    [Benchmark]
    public void ChangeState()
    {
        _grid!.SetState(_hover ? InteractionState.Hover : InteractionState.Idle);
        _hover = !_hover;
        _scene!.RenderFrame();
    }

    /// <summary>Swaps the Style Variants of every Box, and runs the frame.</summary>
    [Benchmark]
    public void ChangeStyleVariant()
    {
        _grid!.SetVariants(_swap);
        _swap = !_swap;
        _scene!.RenderFrame();
    }

    /// <summary>Switches every Box between light and dark, and runs the frame.</summary>
    [Benchmark]
    public void SwitchThemeVariant()
    {
        _grid!.CurrentVariant.Value = _dark ? ThemeVariant.Dark : ThemeVariant.Light;
        _dark = !_dark;
        _scene!.RenderFrame();
    }
}
