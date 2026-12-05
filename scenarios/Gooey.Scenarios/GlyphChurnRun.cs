using System.Globalization;
using System.Runtime.Versioning;
using Gooey.Diagnostics;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Runs the glyph churn Scenario and prints what it did to the Glyph Atlas.</summary>
public static class GlyphChurnRun
{
    /// <summary>The number of cycles run.</summary>
    private const int Cycles = 4;

    /// <summary>Runs the Scenario in a headless window of Direct3D 12.</summary>
    /// <param name="useWarp">Whether to render on the WARP software adapter.</param>
    /// <returns>The exit code: <c>0</c> when every step was presented and glyphs left the atlas.</returns>
    [SupportedOSPlatform("windows10.0.19045")]
    public static int Run(bool useWarp)
    {
        using var headless = new HeadlessWindow(new Gooey.Rendering.D3D12.Direct3D12Backend { UseWarp = useWarp }, GlyphChurnScenario.WindowSize);
        var scenario = new GlyphChurnScenario(headless.Window);
        var frames = new FrameRecord[Cycles * GlyphChurnScenario.StepsPerCycle];
        var presented = 0;
        for (var step = 0; step < frames.Length; step++)
        {
            scenario.Show(step);
            headless.RenderFrames();
            if (headless.Timeline.TryGetLatest(out var frame) && (presented == 0 || frame.FrameNumber > frames[presented - 1].FrameNumber))
                frames[presented++] = frame;
        }

        var run = frames.AsSpan(0, presented).ToArray();
        Print($"Adapter: {(useWarp ? "WARP" : "hardware")}");
        Print($"Frames presented: {run.Length}");
        Print($"Glyph pictures rasterized: {run.Sum(static frame => (long)frame.Glyphs.Rasterized)}");
        Print($"Glyph pictures evicted: {run.Sum(static frame => (long)frame.Glyphs.Evicted)}");
        Print($"Bytes of atlas pixels uploaded: {run.Sum(static frame => frame.Glyphs.UploadedBytes)}");
        Print($"Most extra draw passes of one frame: {run.Max(static frame => frame.Glyphs.ExtraPasses)}");
        Print($"Atlas pages: {run[^1].Glyphs.Pages}, staging bytes kept: {run[^1].Glyphs.StagingBytes}");

        if (run.Length == frames.Length && run.Sum(static frame => (long)frame.Glyphs.Evicted) > 0)
            return 0;

        Console.Error.WriteLine("A step was not presented, or no glyph left the atlas.");

        return 1;
    }

    /// <summary>Prints a line with invariant numbers.</summary>
    /// <param name="line">The line.</param>
    private static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
