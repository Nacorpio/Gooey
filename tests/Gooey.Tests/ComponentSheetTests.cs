using Gooey;
using Gooey.Components;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests, through the recording backend and the fake fonts, that every sheet of the Icon Button, Toggle Button, Checkbox and Switch draws each Part of each state in the color its Style Variant and Theme Variant give it, which runs on every operating system.</summary>
public sealed class ComponentSheetTests
{
    /// <summary>The font family of the fake fonts.</summary>
    private const string Family = "Fake";

    /// <summary>Gets the sheets that are tested.</summary>
    /// <returns>The sheets, each made when the test runs.</returns>
    public static IEnumerable<Func<ComponentSheet>> AllSheets()
    {
        yield return static () => new IconButtonSheet();
        yield return static () => new ToggleButtonSheet();
        yield return static () => new CheckboxSheet();
        yield return static () => new SwitchSheet();
    }

    /// <summary>Checks the quads and Glyph Runs of every cell of every sheet against the Tokens the Gooey Theme gives them.</summary>
    /// <param name="sheet">The sheet.</param>
    [Test]
    [MethodDataSource(nameof(AllSheets))]
    public async Task Every_state_of_every_row_is_drawn_in_its_tokens_in_every_sheet(ComponentSheet sheet)
    {
        var failures = new List<string>();
        foreach (var (themeVariant, density, direction) in ComponentSheet.Sheets())
        {
            var gpu = new RecordingGpuBackend();
            using var scene = new FakeFontScene(gpu, ComponentSheet.MakeEnvironment(Family, themeVariant, density), size: new PixelSize(sheet.Width, sheet.Height));
            sheet.Mount(scene.Window, Family, themeVariant, direction);
            scene.RenderFrames();

            var theme = ComponentSheet.MakeTheme(Family);
            var quads = gpu.LastFrame.Quads.ToArray();
            var runs = gpu.LastFrame.GlyphRuns.ToArray();
            var name = sheet.GoldenName(themeVariant, density, direction);
            var quadsPerCell = sheet.Parts(0).Count(static part => !part.IsText);
            var runsPerCell = sheet.Parts(0).Count(static part => part.IsText);
            var cells = sheet.Rows.Count * sheet.States.Count;
            if (quads.Length != 1 + (cells * quadsPerCell) || runs.Length != cells * runsPerCell)
            {
                failures.Add($"{name}: {quads.Length} quads and {runs.Length} runs, not {1 + (cells * quadsPerCell)} and {cells * runsPerCell}.");

                continue;
            }

            var cell = 0;
            for (var row = 0; row < sheet.Rows.Count; row++)
            {
                for (var column = 0; column < sheet.States.Count; column++, cell++)
                {
                    var quad = 1 + (cell * quadsPerCell);
                    var run = cell * runsPerCell;
                    foreach (var part in sheet.Parts(row))
                    {
                        if (part.IsText)
                        {
                            var expectedText = part.Part!.Resolve(theme, themeVariant, part.Variant)[sheet.States[column] & part.Mask].TextColor;
                            Check(failures, $"{name} {sheet.Rows[row]} {sheet.StateNames[column]} {part.Part.Name} text", runs[run++].Color, expectedText);
                        }
                        else if (part.Part is { } style)
                        {
                            var expectedFill = style.Resolve(theme, themeVariant, part.Variant)[sheet.States[column] & part.Mask].Fill;
                            Check(failures, $"{name} {sheet.Rows[row]} {sheet.StateNames[column]} {style.Name} fill", quads[quad++].Color, expectedFill);
                        }
                        else
                        {
                            quad++;
                        }
                    }
                }
            }
        }

        await Assert.That(string.Join(Environment.NewLine, failures)).IsEqualTo(string.Empty);
    }

    /// <summary>Checks that a mirrored sheet lays its cells out from the right, and a standard sheet from the left.</summary>
    /// <param name="sheet">The sheet.</param>
    [Test]
    [MethodDataSource(nameof(AllSheets))]
    public async Task A_mirrored_sheet_lays_its_cells_out_from_the_right(ComponentSheet sheet)
    {
        var standard = FirstQuadXs(sheet, FlowDirection.Standard);
        var mirrored = FirstQuadXs(sheet, FlowDirection.Mirrored);

        await Assert.That(standard[0]).IsLessThan(standard[^1]);
        await Assert.That(mirrored[0]).IsGreaterThan(mirrored[^1]);
    }

    /// <summary>Helper: the left edges of the first quad of each cell of the first row of a sheet, which is the outermost Part drawn.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="direction">The direction of the sheet.</param>
    /// <returns>The edges, in tree order.</returns>
    private static float[] FirstQuadXs(ComponentSheet sheet, FlowDirection direction)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, ComponentSheet.MakeEnvironment(Family, ThemeVariant.Light, Density.Normal), size: new PixelSize(sheet.Width, sheet.Height));
        sheet.Mount(scene.Window, Family, ThemeVariant.Light, direction);
        scene.RenderFrames();
        var quadsPerCell = sheet.Parts(0).Count(static part => !part.IsText);

        return [.. gpu.LastFrame.Quads.ToArray().Skip(1).Where((_, i) => i % quadsPerCell == 0).Take(sheet.States.Count).Select(static quad => quad.Bounds.X)];
    }

    /// <summary>Helper: records a failure when two colors differ.</summary>
    /// <param name="failures">The failures.</param>
    /// <param name="what">What was drawn.</param>
    /// <param name="actual">The color that was drawn.</param>
    /// <param name="expected">The color that is expected, or <see langword="null"/> when the Part Style sets none, which is a failure too.</param>
    private static void Check(List<string> failures, string what, Color actual, Color? expected)
    {
        if (expected is not { } color)
            failures.Add($"{what}: the Part Style sets no color.");
        else if (actual != color)
            failures.Add($"{what}: drawn {actual}, expected {color}.");
    }
}
