namespace Gooey.Testing;

/// <summary>A dense window of 5,000 stateful Boxes in two Style Variants, which the style benchmarks, the Scenario and the tests share.</summary>
/// <remarks>
/// <para>
/// Every Box has a <see cref="PartStyler"/> of the same Part Style. Even Boxes are in the default Style Variant and odd
/// ones in the <see cref="Danger"/> Variant, which a Theme styles with its own Tokens. The Part Style sets a fill and a
/// corner radius for the idle, hover and pressed states, so a state change, a Variant change and a Theme Variant switch
/// each restyle all 5,000 Boxes.
/// </para>
/// <para>
/// The grid makes the Environment of the window first, so the window can be opened with it, and then mounts its Boxes.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var grid = new StyleGrid();
/// using var headless = new HeadlessWindow(gpu, StyleGrid.WindowSize, grid.Environment);
/// grid.Mount(headless.Window);
/// grid.SetState(InteractionState.Hover);
/// headless.RenderFrames();
/// </code>
/// </example>
public sealed class StyleGrid
{
    /// <summary>The number of Boxes in a row.</summary>
    public const int Columns = 100;

    /// <summary>The number of rows.</summary>
    public const int Rows = 50;

    /// <summary>The number of Boxes.</summary>
    public const int Count = Columns * Rows;

    /// <summary>The client size of the window the grid fits.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>The Style Variant of the odd Boxes.</summary>
    public static readonly StyleVariant Danger = new("danger");

    /// <summary>The Stylers of the Boxes, in the order they were added.</summary>
    private readonly PartStyler[] _stylers = new PartStyler[Count];

    /// <summary>The Part Style of every Box.</summary>
    private readonly PartStyle _part;

    /// <summary>Creates a grid with its Tokens, Part Style and Themes, before any Box exists.</summary>
    public StyleGrid()
    {
        Registry = new TokenRegistry();
        var surface = Registry.Declare("color.surface", new Color(0.9f, 0.9f, 0.9f), "The surface.");
        var surfaceHover = Registry.Declare("color.surface-hover", new Color(0.8f, 0.8f, 0.9f), "The hovered surface.");
        var surfacePressed = Registry.Declare("color.surface-pressed", new Color(0.6f, 0.6f, 0.8f), "The pressed surface.");
        var radius = Registry.Declare("radius.md", 4f, "The corner radius.");
        var dangerSurface = Registry.Declare("cell.danger.surface", Color.Black, "The surface of a danger cell.");
        var dangerHover = Registry.Declare("cell.danger.surface-hover", Color.Black, "The hovered surface of a danger cell.");
        _part = PartStyle.Create("Cell.Root")
            .WithFill(surface)
            .WithFill(InteractionState.Hover, surfaceHover)
            .WithFill(InteractionState.Pressed, surfacePressed)
            .WithCornerRadius(radius)
            .WithVariant(Danger, variant => variant.WithFill(dangerSurface).WithFill(InteractionState.Hover, dangerHover));

        Light = Theme.Create(Registry)
            .With(dangerSurface, new Color(0.8f, 0.1f, 0.1f))
            .With(dangerHover, new Color(0.9f, 0.2f, 0.2f))
            .With(ThemeVariant.Dark, surface, new Color(0.15f, 0.15f, 0.15f))
            .With(ThemeVariant.Dark, surfaceHover, new Color(0.25f, 0.25f, 0.3f))
            .With(ThemeVariant.Dark, dangerSurface, new Color(0.6f, 0.05f, 0.05f));
        Rounded = Light.Derive().With(radius, 10f);
        CurrentTheme = new Signal<Theme>(Light);
        CurrentVariant = new Signal<ThemeVariant>(ThemeVariant.Light);
        Environment = EnvironmentValues.Empty.WithTheme(CurrentTheme).WithThemeVariant(CurrentVariant);
    }

    /// <summary>Gets the Part Style of every Box.</summary>
    public PartStyle Part => _part;

    /// <summary>Gets the registry of the Tokens.</summary>
    public TokenRegistry Registry { get; }

    /// <summary>Gets the Theme the grid starts with, which styles light and dark.</summary>
    public Theme Light { get; }

    /// <summary>Gets a Theme that inherits from <see cref="Light"/> and sets another corner radius.</summary>
    public Theme Rounded { get; }

    /// <summary>Gets the Signal that holds the Theme of the window. Writing it restyles every Box.</summary>
    public Signal<Theme> CurrentTheme { get; }

    /// <summary>Gets the Signal that holds the Theme Variant of the window. Writing it restyles every Box.</summary>
    public Signal<ThemeVariant> CurrentVariant { get; }

    /// <summary>Gets the Environment to open the window with.</summary>
    public EnvironmentValues Environment { get; }

    /// <summary>Gets the Stylers of the Boxes, which exist once <see cref="Mount"/> has run.</summary>
    public IReadOnlyList<PartStyler> Stylers => _stylers;

    /// <summary>Adds the Boxes to a window.</summary>
    /// <param name="window">The window, opened with <see cref="Environment"/>, of <see cref="WindowSize"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="window"/> is <see langword="null"/>.</exception>
    public void Mount(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        window.Mount(
            static (setup, grid) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, WindowSize.Width, WindowSize.Height), Color.White);
                for (var i = 0; i < Count; i++)
                {
                    var box = root.AddBox(new Rect(i % Columns * 19f, i / Columns * 21f, 17f, 19f), Color.Black);
                    grid._stylers[i] = setup.Style(box, grid._part, i % 2 == 0 ? StyleVariant.Default : Danger);
                }

                return root;
            },
            this);
    }

    /// <summary>Sets the interaction state of every Box.</summary>
    /// <param name="state">The state.</param>
    public void SetState(InteractionState state)
    {
        foreach (var styler in _stylers)
            styler.State = state;
    }

    /// <summary>Moves every Box to the other Style Variant, so the default ones become danger ones and the reverse.</summary>
    /// <param name="swapped"><see langword="true"/> for the swapped assignment, <see langword="false"/> for the first.</param>
    public void SetVariants(bool swapped)
    {
        for (var i = 0; i < _stylers.Length; i++)
            _stylers[i].Variant = (i % 2 == 0) != swapped ? StyleVariant.Default : Danger;
    }
}
