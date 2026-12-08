using Gooey;
using Gooey.Diagnostics;
using Gooey.Input;
using Gooey.Scenarios;
using Gooey.Testing;

/// <summary>Tests that the Frame Timeline records the time from the oldest Input Event of a frame to its present.</summary>
public sealed class InputLatencyTests
{
    /// <summary>Checks that a frame without an Input Event reports no latency.</summary>
    [Test]
    public async Task A_frame_without_input_reports_no_latency()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);

        scene.RenderFrames();
        scene.Window.Timeline.TryGetLatest(out var frame);

        await Assert.That(frame.InputLatency).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Checks that the latency of a frame counts from when the platform received the Input Event.</summary>
    [Test]
    public async Task A_frame_reports_the_time_since_the_platform_received_its_input()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        scene.Window.Root.AddBehavior(new FlipOnKey(box));
        scene.RenderFrames();

        scene.PressKey(Key.A);
        Thread.Sleep(30);
        scene.RenderFrames();
        scene.Window.Timeline.TryGetLatest(out var frame);

        await Assert.That(frame.InputLatency).IsGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(30));
    }

    /// <summary>Checks that a frame with two Input Events counts from the older one.</summary>
    [Test]
    public async Task A_frame_with_two_inputs_reports_the_latency_of_the_older_one()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        scene.Window.Root.AddBehavior(new FlipOnKey(box));
        scene.RenderFrames();

        scene.SendKey(Key.A);
        Thread.Sleep(40);
        scene.SendKey(Key.B);
        scene.RenderFrames();
        scene.Window.Timeline.TryGetLatest(out var frame);

        await Assert.That(frame.InputLatency).IsGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(40));
    }

    /// <summary>Checks that an Input Event that asks for no frame does not make a later frame look late.</summary>
    [Test]
    public async Task An_input_that_changes_nothing_does_not_count_toward_a_later_frame()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        scene.RenderFrames();

        scene.PressKey(Key.A);
        Thread.Sleep(40);
        box.Fill = Color.White;
        scene.RenderFrames();
        scene.Window.Timeline.TryGetLatest(out var frame);

        await Assert.That(frame.InputLatency).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Checks that the Scenario reports a latency for each key press and each pointer move.</summary>
    [Test]
    public async Task The_scenario_reports_the_latency_of_key_and_pointer_input()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var scenario = new InputLatencyScenario(scene.Window, input => scene.Send(input), scene.RenderFrames, "Fake");

        var key = scenario.SendKey();
        var pointer = scenario.SendPointer();

        await Assert.That(key).IsGreaterThan(TimeSpan.Zero);
        await Assert.That(pointer).IsGreaterThan(TimeSpan.Zero);
    }

    /// <summary>Checks that the Scenario sends its input to a dense window.</summary>
    [Test]
    public async Task The_window_of_the_scenario_is_dense()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        scene.Window.Resize(InputLatencyScenario.WindowSize);
        scene.RenderFrames();
        var scenario = new InputLatencyScenario(scene.Window, input => scene.Send(input), scene.RenderFrames, "Fake");

        scenario.SendKey();

        await Assert.That(gpu.LastFrame.Quads.Length + gpu.LastFrame.GlyphRuns.Length).IsGreaterThan(700);
    }

    /// <summary>Changes the fill of a Box on each key press.</summary>
    /// <param name="box">The Box.</param>
    private sealed class FlipOnKey(Box box) : KeyBehavior
    {
        /// <inheritdoc/>
        protected override void OnKey(in KeyInput key, ref InputContext context) =>
            box.Fill = box.Fill == Color.Black ? Color.White : Color.Black;
    }
}
