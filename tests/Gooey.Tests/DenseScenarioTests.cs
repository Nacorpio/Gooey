using Gooey;
using Gooey.Scenarios;
using Gooey.Testing;

/// <summary>Tests that the Icon Button and Toggle Scenarios, which Windows judges against their Performance Budgets, run here over the recording backend: each step presents one frame, and the UI thread allocates nothing.</summary>
[NotInParallel]
public sealed class DenseScenarioTests
{
    /// <summary>The font family of the fake fonts.</summary>
    private const string Family = "Fake";

    /// <summary>Checks that every move of the Icon Button Scenario presents a frame and allocates nothing.</summary>
    [Test]
    public async Task The_icon_button_scenario_presents_a_frame_for_each_move_and_allocates_nothing()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), IconButtonScenario.CreateEnvironment(Family), size: IconButtonScenario.WindowSize);
        var scenario = new IconButtonScenario(scene.Window, input => scene.Send(input), scene.RenderFrames);
        AllocationWarmUp.Run(_ => scenario.HoverNext());

        var presented = scene.Window.Timeline.FramesPresented;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 300; i++)
            scenario.HoverNext();

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsEqualTo(0L);
        await Assert.That(scene.Window.Timeline.FramesPresented - presented).IsEqualTo(300L);
    }

    /// <summary>Checks that every click of the Toggle Scenario presents a frame and allocates nothing.</summary>
    [Test]
    public async Task The_toggle_scenario_presents_a_frame_for_each_click_and_allocates_nothing()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), ToggleScenario.CreateEnvironment(Family), size: ToggleScenario.WindowSize);
        var scenario = new ToggleScenario(scene.Window, input => scene.Send(input), scene.RenderFrames);
        AllocationWarmUp.Run(_ => scenario.ClickNext());

        var presented = scene.Window.Timeline.FramesPresented;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 300; i++)
            scenario.ClickNext();

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsEqualTo(0L);
        await Assert.That(scene.Window.Timeline.FramesPresented - presented).IsEqualTo(300L);
    }
}
