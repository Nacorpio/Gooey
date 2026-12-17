using Gooey;
using Gooey.Components;

/// <summary>One Part of a Component as a cell of a sheet draws it: the Part Style it takes its colors from, and what it is drawn as.</summary>
/// <param name="Part">The Part Style, or <see langword="null"/> for an Element that is only there to take the pointer, which draws a transparent quad.</param>
/// <param name="Variant">The Style Variant the Part has in the row.</param>
/// <param name="IsText">Whether the Part is a Glyph Run, and not a quad.</param>
/// <param name="Mask">The states of the cell that reach this Part: the focus ring only sees focus and disabled.</param>
public readonly record struct CellPart(PartStyle? Part, StyleVariant Variant, bool IsText, InteractionState Mask = (InteractionState)255);

/// <summary>The test definition of a Component's states: a sheet that shows every state (columns) of every row of looks in one Theme Variant, Density and direction, which both the recording-backend test and the golden images are generated from.</summary>
/// <remarks>
/// <para>
/// A subclass says how one cell is mounted and which Parts the cell draws, in draw order. Adding a state, a row or a
/// Density here adds its cases to both kinds of test, and adds its golden images.
/// </para>
/// </remarks>
public abstract class ComponentSheet
{
    /// <summary>Gets the name of the Component, which names the golden images and the folder they are in.</summary>
    public abstract string Name { get; }

    /// <summary>Gets the names of the rows, such as the Style Variants.</summary>
    public abstract IReadOnlyList<string> Rows { get; }

    /// <summary>Gets the width of a window that holds a sheet at any Density.</summary>
    public virtual int Width => 760;

    /// <summary>Gets the height of a window that holds a sheet at any Density.</summary>
    public virtual int Height => 220;

    /// <summary>Gets the names of the states, in the order of the columns.</summary>
    public IReadOnlyList<string> StateNames => ButtonGrid.StateNames;

    /// <summary>Gets the states the cells start in, in the order of <see cref="StateNames"/>.</summary>
    public IReadOnlyList<InteractionState> States => ButtonGrid.States;

    /// <summary>Mounts one cell.</summary>
    /// <param name="row">The Element of the row.</param>
    /// <param name="rowIndex">The index of the row in <see cref="Rows"/>.</param>
    /// <param name="stateName">The name of the state, which is the label of the cell.</param>
    /// <param name="state">The state the cell starts in.</param>
    public abstract void AddCell(Element row, int rowIndex, string stateName, InteractionState state);

    /// <summary>Gets the Parts a cell of a row draws, in the order the tree draws them: quads and Glyph Runs each in tree order.</summary>
    /// <param name="rowIndex">The index of the row.</param>
    /// <returns>The Parts.</returns>
    public abstract IReadOnlyList<CellPart> Parts(int rowIndex);

    /// <summary>Gets the cases of every sheet: each Theme Variant, Density and direction.</summary>
    /// <returns>The cases.</returns>
    public static IEnumerable<(ThemeVariant Theme, Density Density, FlowDirection Direction)> Sheets() => ButtonGrid.Sheets();

    /// <summary>Gets the name of the golden image of a sheet.</summary>
    /// <param name="theme">The Theme Variant.</param>
    /// <param name="density">The Density.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The name of the file, such as <c>checkbox-light-normal-ltr.png</c>.</returns>
    public string GoldenName(ThemeVariant theme, Density density, FlowDirection direction) =>
        $"{Name}-{theme.Name}-{density.Name}-{(direction == FlowDirection.Mirrored ? "rtl" : "ltr")}.png";

    /// <summary>Makes the Environment of a sheet.</summary>
    /// <param name="family">The font family to set the text and the icons in.</param>
    /// <param name="theme">The Theme Variant.</param>
    /// <param name="density">The Density.</param>
    /// <param name="iconFamily">The font family to set the icons in, or <see langword="null"/> for <paramref name="family"/>.</param>
    /// <returns>The Environment to open the window with.</returns>
    public static EnvironmentValues MakeEnvironment(string family, ThemeVariant theme, Density density, string? iconFamily = null) =>
        EnvironmentValues.Empty.WithTheme(MakeTheme(family, iconFamily)).WithThemeVariant(theme).WithDensity(density);

    /// <summary>Makes the Theme of the sheets: the Gooey Theme, with the font of the tests for the text and the icons.</summary>
    /// <param name="family">The font family to set the text in, and the icons unless <paramref name="iconFamily"/> is given.</param>
    /// <param name="iconFamily">The font family to set the icons in, or <see langword="null"/> for <paramref name="family"/>.</param>
    /// <returns>The Theme.</returns>
    public static Theme MakeTheme(string family, string? iconFamily = null) => GooeyTheme.Theme.Derive()
        .With(GooeyTokens.FontBody, new Font(family, 13f))
        .With(GooeyTokens.FontIcon, new Font(iconFamily ?? family, 16f));

    /// <summary>Adds a sheet to a window: its background, and one row of cells for each row of the sheet.</summary>
    /// <param name="window">The window, opened with <see cref="MakeEnvironment"/>, of <see cref="Width"/> by <see cref="Height"/>.</param>
    /// <param name="family">The font family the Environment was made with.</param>
    /// <param name="theme">The Theme Variant the Environment was made with.</param>
    /// <param name="direction">The direction the sheet flows in.</param>
    /// <param name="iconFamily">The font family the Environment set the icons in, or <see langword="null"/> for <paramref name="family"/>.</param>
    public void Mount(Window window, string family, ThemeVariant theme, FlowDirection direction, string? iconFamily = null)
    {
        var sheet = window.AddBox(new Rect(0f, 0f, Width, Height), MakeTheme(family, iconFamily).Get(GooeyTokens.Background, theme));
        sheet.FlowDirection = direction;
        sheet.Layout = new FlexLayout { Axis = LayoutAxis.Vertical, RowGap = 8f, Padding = new LayoutInsets(8f) };

        for (var rowIndex = 0; rowIndex < Rows.Count; rowIndex++)
        {
            var row = ((Element)sheet).AddGroup();
            row.Layout = new FlexLayout { ColumnGap = 8f, Alignment = LayoutAlignment.Center };
            for (var i = 0; i < States.Count; i++)
                AddCell(row, rowIndex, StateNames[i], States[i]);
        }
    }
}
