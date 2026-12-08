using System.Globalization;
using System.Runtime.Versioning;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Runs the input latency Scenario and prints the median and 99th percentile latency of key and pointer input.</summary>
public static class InputLatencyRun
{
    /// <summary>The number of events of each kind that are not measured, which rasterize the glyphs and grow the buffers.</summary>
    private const int WarmUpEvents = 100;

    /// <summary>The number of events of each kind that are measured.</summary>
    private const int MeasuredEvents = 1000;

    /// <summary>Runs the Scenario in a headless window of Direct3D 12.</summary>
    /// <param name="useWarp">Whether to render on the WARP software adapter.</param>
    /// <returns>The exit code: <c>0</c> when every event presented a frame that reports its latency.</returns>
    [SupportedOSPlatform("windows10.0.19045")]
    public static int Run(bool useWarp)
    {
        using var headless = new HeadlessWindow(new Gooey.Rendering.D3D12.Direct3D12Backend { UseWarp = useWarp }, InputLatencyScenario.WindowSize);
        var scenario = new InputLatencyScenario(headless.Window, input => headless.Platform.SendInput(input), headless.RenderFrames);

        try
        {
            for (var i = 0; i < WarmUpEvents; i++)
            {
                scenario.SendKey();
                scenario.SendPointer();
            }

            var keys = new double[MeasuredEvents];
            var pointers = new double[MeasuredEvents];
            for (var i = 0; i < MeasuredEvents; i++)
            {
                keys[i] = scenario.SendKey().TotalMilliseconds;
                pointers[i] = scenario.SendPointer().TotalMilliseconds;
            }

            Array.Sort(keys);
            Array.Sort(pointers);

            Print($"Adapter: {(useWarp ? "WARP" : "hardware")}");
            Print($"Events measured: {MeasuredEvents} key presses and {MeasuredEvents} pointer moves");
            Print($"Key median latency (ms): {Percentile(keys, 0.5):F3}");
            Print($"Key 99th percentile latency (ms): {Percentile(keys, 0.99):F3}");
            Print($"Pointer median latency (ms): {Percentile(pointers, 0.5):F3}");
            Print($"Pointer 99th percentile latency (ms): {Percentile(pointers, 0.99):F3}");
            Print($"Input latency 99th percentile (ms): {Math.Max(Percentile(keys, 0.99), Percentile(pointers, 0.99)):F3}");

            return 0;
        }
        catch (InvalidOperationException exception)
        {
            Console.Error.WriteLine(exception.Message);

            return 1;
        }
    }

    /// <summary>Prints a line with invariant numbers.</summary>
    /// <param name="line">The line.</param>
    private static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));

    /// <summary>Reads a percentile of sorted values.</summary>
    /// <param name="sorted">The values, smallest first.</param>
    /// <param name="fraction">The fraction of the values at or below the result.</param>
    /// <returns>The value.</returns>
    private static double Percentile(double[] sorted, double fraction) => sorted[(int)Math.Ceiling(sorted.Length * fraction) - 1];
}
