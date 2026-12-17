using Gooey;
using Gooey.Components;

/// <summary>The one test definition of the Button: the grid of states, Style Variants, Theme Variants, Densities and directions that both the recording backend checks and the golden images are generated from.</summary>
/// <remarks>
/// <para>
/// A sheet shows one Button for each Style Variant (rows) and state (columns) in one Theme Variant, Density and direction.
/// Adding a state, a Style Variant or a Density here adds its cases to both kinds of test, and adds its golden images.
/// </para>
/// </remarks>
public static class ButtonGrid
{
    /// <summary>The name of the sheet's states, in the order of its columns.</summary>
    public static readonly string[] StateNames = ["idle", "hover", "pressed", "focus", "focus-visible", "disabled", "inactive-window"];

    /// <summary>The states the Buttons of the columns start in, in the order of <see cref="StateNames"/>.</summary>
    public static readonly InteractionState[] States =
    [
        InteractionState.Idle,
        InteractionState.Hover,
        InteractionState.Pressed,
        InteractionState.Focused,
        InteractionState.Focused | InteractionState.FocusVisible,
        InteractionState.Disabled,
        InteractionState.Focused | InteractionState.InactiveWindow,
    ];

    /// <summary>The Style Variants of the rows.</summary>
    public static readonly StyleVariant[] Variants = [ButtonVariants.Primary, ButtonVariants.Secondary, ButtonVariants.Ghost, ButtonVariants.Danger];

    /// <summary>The Theme Variants of the sheets.</summary>
    public static readonly ThemeVariant[] ThemeVariants = [ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.HighContrast];

    /// <summary>The Densities of the sheets.</summary>
    public static readonly Density[] Densities = [Density.Compact, Density.Normal, Density.Roomy];

    /// <summary>The directions of the sheets.</summary>
    public static readonly FlowDirection[] Directions = [FlowDirection.Standard, FlowDirection.Mirrored];

    /// <summary>The width of a window that holds a sheet at any Density.</summary>
    public const int SheetWidth = 760;

    /// <summary>The height of a window that holds a sheet at any Density.</summary>
    public const int SheetHeight = 220;

    /// <summary>Gets the cases of every sheet: each Theme Variant, Density and direction.</summary>
    /// <returns>The cases.</returns>
    public static IEnumerable<(ThemeVariant Theme, Density Density, FlowDirection Direction)> Sheets() =>
        from theme in ThemeVariants
        from density in Densities
        from direction in Directions
        select (theme, density, direction);

    /// <summary>Gets the name of the golden image of a sheet.</summary>
    /// <param name="theme">The Theme Variant.</param>
    /// <param name="density">The Density.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The name of the file, such as <c>button-light-normal-ltr.png</c>.</returns>
    public static string GoldenName(ThemeVariant theme, Density density, FlowDirection direction) =>
        $"button-{theme.Name}-{density.Name}-{(direction == FlowDirection.Mirrored ? "rtl" : "ltr")}.png";

    /// <summary>Makes the Theme of the sheets: the Gooey Theme, with the font of the tests.</summary>
    /// <param name="family">The font family to set the Buttons in.</param>
    /// <returns>The Theme.</returns>
    public static Theme MakeTheme(string family) => GooeyTheme.Theme.Derive()
        .With(GooeyTokens.FontBody, new Font(family, 13f));

    /// <summary>Makes the Environment of a sheet.</summary>
    /// <param name="family">The font family to set the Buttons in.</param>
    /// <param name="theme">The Theme Variant.</param>
    /// <param name="density">The Density.</param>
    /// <returns>The Environment to open the window with.</returns>
    public static EnvironmentValues MakeEnvironment(string family, ThemeVariant theme, Density density) =>
        EnvironmentValues.Empty.WithTheme(MakeTheme(family)).WithThemeVariant(theme).WithDensity(density);

    /// <summary>Adds a sheet to a window: its background, and one row of Buttons for each Style Variant.</summary>
    /// <param name="window">The window, opened with <see cref="MakeEnvironment"/>, of <see cref="SheetWidth"/> by <see cref="SheetHeight"/>.</param>
    /// <param name="family">The font family the Environment was made with.</param>
    /// <param name="theme">The Theme Variant the Environment was made with.</param>
    /// <param name="direction">The direction the sheet flows in.</param>
    public static void Mount(Window window, string family, ThemeVariant theme, FlowDirection direction)
    {
        var sheet = window.AddBox(new Rect(0f, 0f, SheetWidth, SheetHeight), MakeTheme(family).Get(GooeyTokens.Background, theme));
        sheet.FlowDirection = direction;
        sheet.Layout = new FlexLayout { Axis = LayoutAxis.Vertical, RowGap = 8f, Padding = new LayoutInsets(8f) };

        foreach (var variant in Variants)
        {
            var row = ((Element)sheet).AddGroup();
            row.Layout = new FlexLayout { ColumnGap = 8f, Alignment = LayoutAlignment.Center };
            for (var i = 0; i < States.Length; i++)
                row.Mount(Button.Create, new ButtonProps(StateNames[i]) { Variant = variant, InitialState = States[i] });
        }
    }
}
