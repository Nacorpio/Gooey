using System.Runtime.Versioning;
using Gooey;
using Gooey.Components;
using Gooey.Testing;

/// <summary>Tests that every sheet of the Icon Button, Toggle Button, Checkbox and Switch (states by rows, in each Theme Variant, Density and direction) matches its golden image, rendered on WARP with a small tolerance.</summary>
/// <remarks>
/// <para>
/// The sheets come from <see cref="ComponentSheet"/>, which the recording-backend tests use too, so adding a state, a row
/// or a Density adds its golden images. The test needs Windows, where Segoe UI and WARP are, and draws the icons in the
/// Lucide font that the package ships. It is skipped while <c>Golden/&lt;name&gt;</c> holds no image. To record them, run the
/// test on Windows with <c>GOOEY_RECORD_GOLDEN=1</c>, review the images it writes to <c>golden-recorded</c> beside the test
/// output, and copy them to <c>tests/Gooey.Tests/Golden/&lt;name&gt;</c>.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class ComponentSheetGoldenTests
{
    /// <summary>The largest difference allowed in any channel of a golden image, as for the golden images of text.</summary>
    private const int GoldenTolerance = 8;

    /// <summary>The font family of the Gooey Theme.</summary>
    private const string Family = "Segoe UI";

    /// <summary>Checks every sheet of a Component against its golden image, or records the sheets when asked to.</summary>
    /// <param name="sheet">The sheet.</param>
    [Test]
    [MethodDataSource(typeof(ComponentSheetTests), nameof(ComponentSheetTests.AllSheets))]
    public void Every_sheet_matches_its_golden_image(ComponentSheet sheet)
    {
        Skip.Unless(OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045), "Golden images are rendered on WARP, which needs Windows.");

        var directory = Path.Combine(AppContext.BaseDirectory, "Golden", sheet.Name);
        var recording = Environment.GetEnvironmentVariable("GOOEY_RECORD_GOLDEN") == "1";
        Skip.Unless(recording || (Directory.Exists(directory) && Directory.GetFiles(directory, "*.png").Length > 0), $"No golden images of the {sheet.Name} are recorded yet. Run this test with GOOEY_RECORD_GOLDEN=1 on Windows.");
        Skip.Unless(LucideFont.Register(), "The Lucide font file is not beside the tests.");

        var failures = new List<string>();
        foreach (var (theme, density, direction) in ComponentSheet.Sheets())
        {
            using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(sheet.Width, sheet.Height), ComponentSheet.MakeEnvironment(Family, theme, density, LucideFont.Family));
            sheet.Mount(headless.Window, Family, theme, direction, LucideFont.Family);
            headless.RenderFrames();

            var name = sheet.GoldenName(theme, density, direction);
            if (recording)
            {
                GoldenImage.Save(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "golden-recorded", name));

                continue;
            }

            try
            {
                GoldenImage.AssertMatches(headless.Capture(), Path.Combine(directory, name), GoldenTolerance);
            }
            catch (GoldenImageMismatchException exception)
            {
                failures.Add($"{name}: {exception.Message}");
            }
        }

        if (failures.Count > 0)
            throw new GoldenImageMismatchException(string.Join(Environment.NewLine, failures));
    }
}
