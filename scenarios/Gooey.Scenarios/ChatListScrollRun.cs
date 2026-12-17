using System.Globalization;
using System.Runtime.Versioning;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Runs the Chat List scroll Scenario and checks that scrolling a list of 100,000 messages allocates nothing, and that idle input draws nothing (ADR-0005, ADR-0012).</summary>
/// <remarks>
/// <para>
/// After warm-up steps that build the rows and grow the buffers, the Scenario wheels down and up, moves the pointer over
/// the list, and then lets idle frames run. Each step adds the bytes the UI thread allocated to those the render thread
/// allocated for the frame it presented. Each of those sums must be zero, the wheel must present a frame for every step,
/// the pointer must change the hover of some bubbles, and an idle step must present no frame, so the check cannot pass by
/// drawing nothing.
/// </para>
/// </remarks>
public static class ChatListScrollRun
{
    /// <summary>The number of steps that are not measured, which build the rows and grow the buffers.</summary>
    public const int WarmUpSteps = 400;

    /// <summary>The number of wheel steps down, and of pointer moves, that are measured.</summary>
    public const int Steps = 600;

    /// <summary>The number of wheel steps up that are measured.</summary>
    public const int StepsUp = 300;

    /// <summary>The number of idle steps that are measured.</summary>
    public const int IdleSteps = 120;

    /// <summary>The distance of a wheel step down, in physical pixels: a notch and a half.</summary>
    private const float DistanceDown = 180f;

    /// <summary>The distance of a wheel step up, in physical pixels.</summary>
    private const float DistanceUp = -150f;

    /// <summary>Runs the Scenario in a headless window of Direct3D 12.</summary>
    /// <param name="useWarp">Whether to render on the WARP software adapter.</param>
    /// <returns>The exit code: <c>0</c> when every phase allocated nothing and presented what it should.</returns>
    [SupportedOSPlatform("windows10.0.19045")]
    public static int Run(bool useWarp)
    {
        using var headless = new HeadlessWindow(new Gooey.Rendering.D3D12.Direct3D12Backend { UseWarp = useWarp }, ChatListScrollScenario.WindowSize);
        var scenario = ChatListScrollScenario.For(headless, new Font("Segoe UI", 12f));
        Print($"Adapter: {(useWarp ? "WARP" : "hardware")}");

        return Check(scenario, true, static line => Console.WriteLine(line), static line => Console.Error.WriteLine(line)) == 0 ? 0 : 1;
    }

    /// <summary>Runs every phase of the Scenario and judges it.</summary>
    /// <param name="scenario">The Scenario, whose list is mounted and whose first frame was presented.</param>
    /// <param name="countsRenderThread">Whether the bytes the render thread allocated count, as in CI. A test over a backend that keeps what it is given sets <see langword="false"/>.</param>
    /// <param name="report">Receives a line that says what a phase did.</param>
    /// <param name="fail">Receives a line that says what a phase did wrong.</param>
    /// <returns>The number of phases that failed.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static int Check(ChatListScrollScenario scenario, bool countsRenderThread, Action<string> report, Action<string> fail)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(fail);

        for (var i = 0; i < WarmUpSteps; i++)
            scenario.Wheel(i % 4 == 3 ? DistanceUp : DistanceDown);

        for (var i = 0; i < WarmUpSteps; i++)
            scenario.Move(SweepPoint(i));

        scenario.Wheel(-scenario.Scroller.ScrollOffset.Y);
        var failures = 0;
        failures += Judge("wheel steps down", Measure(Steps, static (scenario, _) => scenario.Wheel(DistanceDown), scenario), Steps, countsRenderThread, report, fail);
        failures += Judge("wheel steps up", Measure(StepsUp, static (scenario, _) => scenario.Wheel(DistanceUp), scenario), StepsUp, countsRenderThread, report, fail);
        failures += Judge("pointer moves", Measure(Steps, static (scenario, step) => scenario.Move(SweepPoint(step)), scenario), null, countsRenderThread, report, fail);
        failures += Judge("idle steps", Measure(IdleSteps, static (scenario, _) => scenario.Idle(), scenario), 0, countsRenderThread, report, fail);

        return failures;
    }

    /// <summary>Gets the point of a step of the pointer sweep, which crosses bubbles, gaps and the margin.</summary>
    /// <param name="step">The number of the step.</param>
    /// <returns>A point over the list.</returns>
    public static Point SweepPoint(int step) => new(40f + (step * 37 % 900), 8f + (step * 53 % 1060));

    /// <summary>Runs the steps of a phase.</summary>
    /// <param name="count">The number of steps.</param>
    /// <param name="step">Runs a step, given the Scenario and the number of the step.</param>
    /// <param name="scenario">The Scenario.</param>
    /// <returns>What each step did.</returns>
    private static ChatListScrollFrame[] Measure(int count, Func<ChatListScrollScenario, int, ChatListScrollFrame> step, ChatListScrollScenario scenario)
    {
        var frames = new ChatListScrollFrame[count];
        for (var i = 0; i < frames.Length; i++)
            frames[i] = step(scenario, i);

        return frames;
    }

    /// <summary>Reports a phase and judges it.</summary>
    /// <param name="name">What the steps of the phase are.</param>
    /// <param name="frames">What each step did.</param>
    /// <param name="expectedPresented">The number of frames the phase must present, or <see langword="null"/> when it must present at least one.</param>
    /// <param name="countsRenderThread">Whether the bytes of the render thread count.</param>
    /// <param name="report">Receives the line that says what the phase did.</param>
    /// <param name="fail">Receives the line that says what the phase did wrong.</param>
    /// <returns><c>0</c> when the phase passed, or <c>1</c>.</returns>
    private static int Judge(string name, ChatListScrollFrame[] frames, int? expectedPresented, bool countsRenderThread, Action<string> report, Action<string> fail)
    {
        var bytes = frames.Sum(frame => countsRenderThread ? frame.AllocatedBytes : frame.UiAllocatedBytes);
        var presented = frames.Count(static frame => frame.IsPresented);
        var times = frames.Select(static frame => frame.FrameTime.TotalMilliseconds).Order().ToArray();
        report(string.Create(CultureInfo.InvariantCulture, $"{frames.Length} {name}: {presented} presented, {bytes} bytes allocated, median {times[times.Length / 2]:F3} ms, slowest {times[^1]:F3} ms"));

        var isOk = bytes == 0 && (expectedPresented is { } expected ? presented == expected : presented > 0);
        if (!isOk)
            fail(string.Create(CultureInfo.InvariantCulture, $"The {frames.Length} {name} allocated {bytes} bytes and presented {presented} frames."));

        return isOk ? 0 : 1;
    }

    /// <summary>Prints a line with invariant numbers.</summary>
    /// <param name="line">The line.</param>
    private static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
