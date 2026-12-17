using System.Globalization;
using System.Runtime.Versioning;
using Gooey.Input;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Runs a dense-screen Scenario that takes one step for each frame, and reports the frame time that a script judges against the Performance Budget, and the bytes the frames allocated (ADR-0012).</summary>
/// <remarks>
/// <para>
/// It prints the same lines as <see cref="ButtonRun"/>, so the script that judges the Button Scenario reads them too. A step
/// must present exactly one frame, and the frames must allocate nothing once the screen is mounted.
/// </para>
/// </remarks>
public static class DenseRun
{
    /// <summary>The frames that are not measured, which rasterize the glyphs, build the tables and grow the buffers.</summary>
    private const int WarmUpFrames = 1100;

    /// <summary>The frames that are measured.</summary>
    private const int MeasuredFrames = 1000;

    /// <summary>Runs a Scenario in a headless window of Direct3D 12.</summary>
    /// <param name="useWarp">Whether to render on the WARP software adapter.</param>
    /// <param name="size">The client size of the window.</param>
    /// <param name="environment">The Environment the window is opened with.</param>
    /// <param name="create">Mounts the screen in the window, given the window, a way to send it an Input Event, and a way to run the requested frame, and returns what takes one step.</param>
    /// <param name="what">What the Scenario shows, for the message of a failure.</param>
    /// <returns>The exit code: <c>0</c> when every step presented a frame, and no frame allocated.</returns>
    [SupportedOSPlatform("windows10.0.19045")]
    public static int Run(bool useWarp, PixelSize size, EnvironmentValues environment, Func<Window, Action<InputEvent>, Action, Action> create, string what)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(create);

        using var headless = new HeadlessWindow(new Gooey.Rendering.D3D12.Direct3D12Backend { UseWarp = useWarp }, size, environment);
        var step = create(headless.Window, input => headless.Platform.SendInput(input), headless.RenderFrames);

        for (var i = 0; i < WarmUpFrames; i++)
            step();

        var times = new double[MeasuredFrames];
        var bytes = 0L;
        var presented = 0;
        var timeline = headless.Timeline;
        for (var i = 0; i < MeasuredFrames; i++)
        {
            var before = timeline.FramesPresented;
            step();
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
            Console.Error.WriteLine($"Only {presented} of {MeasuredFrames} steps presented a frame.");
            failures++;
        }

        if (bytes != 0)
        {
            Console.Error.WriteLine($"The frames allocated {bytes} bytes; {what} must allocate nothing once mounted.");
            failures++;
        }

        return failures == 0 ? 0 : 1;
    }

    /// <summary>Makes an Input Event for the mouse pointer.</summary>
    /// <param name="kind">What the pointer did.</param>
    /// <param name="position">Where the pointer is.</param>
    /// <param name="buttons">The buttons that are down after the event.</param>
    /// <param name="button">The button the event is about.</param>
    /// <returns>The Input Event.</returns>
    public static InputEvent Pointer(PointerEventKind kind, Point position, PointerButtons buttons, PointerButtons button) =>
        new(new PointerInput(kind, position, PointerDevice.Mouse, 0, button, buttons, Gooey.Commands.KeyModifiers.None, System.Diagnostics.Stopwatch.GetTimestamp()));

    /// <summary>Prints a line with invariant numbers.</summary>
    /// <param name="line">The line.</param>
    private static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
