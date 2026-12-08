using System.Globalization;
using System.Runtime.Versioning;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Runs the style Scenario: 5,000 stateful Boxes in two Style Variants, and checks that restyling them allocates nothing on either thread (ADR-0005).</summary>
/// <remarks>
/// <para>
/// After warm-up frames, the Scenario runs steady frames, then frames that each change the interaction state of every Box, the
/// Style Variant of every Box and the Theme Variant of the window. For every frame it adds the bytes the UI thread allocated
/// to those the render thread allocated while it recorded and presented the frame. Each of those sums must be zero, and each
/// change must present a frame, so the check cannot pass by drawing nothing.
/// </para>
/// </remarks>
public static class StyleRun
{
    /// <summary>The number of frames of each kind that are measured.</summary>
    private const int Frames = 60;

    /// <summary>The number of frames that are not measured, which build the tables and grow the buffers.</summary>
    private const int WarmUpFrames = 8;

    /// <summary>Runs the Scenario in a headless window of Direct3D 12.</summary>
    /// <param name="useWarp">Whether to render on the WARP software adapter.</param>
    /// <returns>The exit code: <c>0</c> when every phase allocated nothing and presented what it should.</returns>
    [SupportedOSPlatform("windows10.0.19045")]
    public static int Run(bool useWarp)
    {
        var grid = new StyleGrid();
        using var headless = new HeadlessWindow(new Gooey.Rendering.D3D12.Direct3D12Backend { UseWarp = useWarp }, StyleGrid.WindowSize, grid.Environment);
        grid.Mount(headless.Window);
        headless.RenderFrames();

        var hover = false;
        var swap = false;
        var dark = false;
        var phases = new (string Name, Action? Change, bool IsPresented)[]
        {
            ("steady frames", null, false),
            ("a state change of every Box", () => grid.SetState((hover = !hover) ? InteractionState.Hover : InteractionState.Idle), true),
            ("a Style Variant change of every Box", () => grid.SetVariants(swap = !swap), true),
            ("a Theme Variant switch", () => grid.CurrentVariant.Value = (dark = !dark) ? ThemeVariant.Dark : ThemeVariant.Light, true),
        };

        Print($"Adapter: {(useWarp ? "WARP" : "hardware")}");
        Print($"Boxes: {StyleGrid.Count}, in 2 Style Variants");

        var failures = 0;
        foreach (var (name, change, isPresented) in phases)
        {
            for (var i = 0; i < WarmUpFrames; i++)
                Frame(headless, change);

            var bytes = 0L;
            var presented = 0;
            for (var i = 0; i < Frames; i++)
            {
                var (frameBytes, wasPresented) = Frame(headless, change);
                bytes += frameBytes;
                if (wasPresented)
                    presented++;
            }

            Print($"Bytes allocated by {Frames} frames of {name}: {bytes}, {presented} presented");
            if (bytes != 0 || presented != (isPresented ? Frames : 0))
            {
                Console.Error.WriteLine($"The frames of {name} allocated {bytes} bytes and presented {presented} of {Frames}.");
                failures++;
            }
        }

        return failures == 0 ? 0 : 1;
    }

    /// <summary>Makes a change and runs the frame that follows it.</summary>
    /// <param name="headless">The window.</param>
    /// <param name="change">The change, or <see langword="null"/> for a frame of no change.</param>
    /// <returns>The bytes the UI thread and the render thread allocated, and whether a frame was presented.</returns>
    private static (long Bytes, bool IsPresented) Frame(HeadlessWindow headless, Action? change)
    {
        var timeline = headless.Timeline;
        var presented = timeline.FramesPresented;
        var bytes = GC.GetAllocatedBytesForCurrentThread();

        change?.Invoke();
        headless.Platform.RunPendingFrames();

        // Only the Scenario waits for each frame to be presented, so the bytes that wait may allocate are not counted.
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        headless.Window.Flush();
        if (timeline.FramesPresented == presented || !timeline.TryGetLatest(out var frame))
            return (bytes, false);

        return (bytes + frame.RenderAllocatedBytes, true);
    }

    /// <summary>Prints a line with invariant numbers.</summary>
    /// <param name="line">The line.</param>
    private static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
