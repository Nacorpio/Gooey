using System.Globalization;
using System.Runtime.Versioning;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Runs the Button Scenario and checks that hovering a dense screen of Buttons stays within its Performance Budget and allocates nothing (ADR-0012).</summary>
public static class ButtonRun
{
    /// <summary>The frames that are not measured, which rasterize the glyphs, build the tables and grow the buffers.</summary>
    private const int WarmUpFrames = 1100;

    /// <summary>The frames that are measured.</summary>
    private const int MeasuredFrames = 1000;

    /// <summary>The Performance Budget: the 99th percentile of the time the UI thread and the render thread take for a frame, in milliseconds.</summary>
    private const double BudgetMilliseconds = 8.0;

    /// <summary>Runs the Scenario in a headless window of Direct3D 12.</summary>
    /// <param name="useWarp">Whether to render on the WARP software adapter.</param>
    /// <returns>The exit code: <c>0</c> when every move presented a frame, no frame allocated and the 99th percentile is within the budget.</returns>
    [SupportedOSPlatform("windows10.0.19045")]
    public static int Run(bool useWarp)
    {
        using var headless = new HeadlessWindow(new Gooey.Rendering.D3D12.Direct3D12Backend { UseWarp = useWarp }, ButtonScenario.WindowSize, ButtonScenario.CreateEnvironment());
        var scenario = new ButtonScenario(headless.Window, input => headless.Platform.SendInput(input), headless.RenderFrames);

        for (var i = 0; i < WarmUpFrames; i++)
            scenario.HoverNext();

        var times = new double[MeasuredFrames];
        var bytes = 0L;
        var presented = 0;
        var timeline = headless.Timeline;
        for (var i = 0; i < MeasuredFrames; i++)
        {
            var before = timeline.FramesPresented;
            scenario.HoverNext();
            if (timeline.FramesPresented != before + 1 || !timeline.TryGetLatest(out var frame))
                continue;

            presented++;
            times[i] = (frame.UiTime + frame.RenderTime).TotalMilliseconds;
            bytes += frame.UiAllocatedBytes + frame.RenderAllocatedBytes;
        }

        Array.Sort(times);
        var p99 = times[(int)Math.Ceiling(times.Length * 0.99) - 1];

        Print($"Adapter: {(useWarp ? "WARP" : "hardware")}");
        Print($"Frames presented: {presented} of {MeasuredFrames}");
        Print($"Median frame time (ms): {times[times.Length / 2]:F3}");
        Print($"99th percentile frame time (ms): {p99:F3}");
        Print($"Bytes allocated by {MeasuredFrames} frames: {bytes}");

        var failures = 0;
        if (presented != MeasuredFrames)
        {
            Console.Error.WriteLine($"Only {presented} of {MeasuredFrames} pointer moves presented a frame.");
            failures++;
        }

        if (bytes != 0)
        {
            Console.Error.WriteLine($"The frames allocated {bytes} bytes; a Button must allocate nothing once mounted.");
            failures++;
        }

        if (p99 > BudgetMilliseconds)
        {
            Console.Error.WriteLine($"The 99th percentile frame time of {p99:F3} ms is over the budget of {BudgetMilliseconds:F1} ms.");
            failures++;
        }

        return failures == 0 ? 0 : 1;
    }

    /// <summary>Prints a line with invariant numbers.</summary>
    /// <param name="line">The line.</param>
    private static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
