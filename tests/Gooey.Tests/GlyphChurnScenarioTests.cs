using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Scenarios;
using Gooey.Testing;

/// <summary>Tests that the dense glyph churn Scenario, which cycles through many sizes and scripts, runs without failure and draws every step correctly.</summary>
/// <remarks>
/// <para>
/// The Scenario needs Segoe UI only. The other scripts come from the fonts of the Fallback Chain the machine has, and
/// from missing-glyph boxes where it has none, so the tests assert nothing about which fonts drew them.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class GlyphChurnScenarioTests
{
    /// <summary>
    /// Settles DirectWrite for the steps the test compares once per process, as <see cref="DirectWriteSettling"/> describes.
    /// The second cycle has sizes of its own, so the steps are those of the second cycle.
    /// </summary>
    private static readonly Lazy<bool> _settled = new(static () =>
    {
        DirectWriteSettling.Settle(2, static index => RenderStep(index == 0 ? GlyphChurnScenario.StepsPerCycle : (2 * GlyphChurnScenario.StepsPerCycle) - 1));

        return true;
    });

    /// <summary>Checks that two cycles of the Scenario evict glyphs, overflow single frames, and end with the pixels a fresh window has.</summary>
    [Test]
    public async Task Cycling_through_many_sizes_and_scripts_draws_every_step_correctly()
    {
        _ = _settled.Value;

        using var headless = HeadlessWindow.OpenOnWarp(GlyphChurnScenario.WindowSize);
        var scenario = new GlyphChurnScenario(headless.Window);
        var differences = new List<int>();
        var records = new List<FrameRecord>();

        for (var step = 0; step < 2 * GlyphChurnScenario.StepsPerCycle; step++)
        {
            scenario.Show(step);
            headless.RenderFrames();
            records.Add(headless.Timeline.TryGetLatest(out var frame) ? frame : default);

            // The last step of each cycle is a poster, which needs more glyphs than the atlas holds in one frame.
            if (step >= GlyphChurnScenario.StepsPerCycle && (step % GlyphChurnScenario.StepsPerCycle) is 0 or GlyphChurnScenario.StepsPerCycle - 1)
            {
                if (!headless.Capture().Pixels.SequenceEqual(RenderStep(step).Pixels))
                    differences.Add(step);
            }
        }

        await Assert.That(differences).IsEmpty();
        await Assert.That(records.Sum(static frame => frame.Glyphs.Evicted)).IsGreaterThan(1000);
        await Assert.That(records.Max(static frame => frame.Glyphs.ExtraPasses)).IsGreaterThan(0);
    }

    /// <summary>Checks that the window of the Scenario is dense.</summary>
    [Test]
    public async Task The_window_of_the_scenario_is_dense()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, GlyphChurnScenario.WindowSize);
        var scenario = new GlyphChurnScenario(headless.Window);

        scenario.Show(0);
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Glyphs.Length).IsGreaterThan(2000);
    }

    /// <summary>Helper: draws one step of the Scenario in a window of its own.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The frame.</returns>
    private static FrameImage RenderStep(int step)
    {
        using var headless = HeadlessWindow.OpenOnWarp(GlyphChurnScenario.WindowSize);
        new GlyphChurnScenario(headless.Window).Show(step);
        headless.RenderFrames();

        return headless.Capture();
    }
}
