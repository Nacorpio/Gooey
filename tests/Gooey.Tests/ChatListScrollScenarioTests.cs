using Gooey;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Scenarios;
using Gooey.Testing;

/// <summary>Tests the Chat List scroll Scenario and the gate that judges it, over fake fonts and a recording backend, so they run without Direct3D 12.</summary>
[NotInParallel]
public sealed class ChatListScrollScenarioTests
{
    /// <summary>Checks that the whole run, as CI judges it, passes: no step allocates, the wheel presents every frame and idle steps present none.</summary>
    [Test]
    public async Task The_run_passes_its_gate_on_a_list_of_100000_messages()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), size: ChatListScrollScenario.WindowSize);
        var scenario = Open(scene);
        List<string> failures = [];
        List<string> report = [];

        var failed = ChatListScrollRun.Check(scenario, false, report.Add, failures.Add);

        await Assert.That(failures).IsEmpty();
        await Assert.That(failed).IsEqualTo(0);
        await Assert.That(report.Count).IsEqualTo(4);
    }

    /// <summary>Checks that the list builds only the rows in view of the 100,000 messages, and that the wheel moves it.</summary>
    [Test]
    public async Task The_list_builds_only_the_rows_in_view_and_the_wheel_scrolls_it()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, size: ChatListScrollScenario.WindowSize);
        var scenario = Open(scene);
        var rows = gpu.LastFrame.Quads.Length;

        var frame = scenario.Wheel(1000f);

        await Assert.That(frame.IsPresented).IsTrue();
        await Assert.That(scenario.Scroller.ScrollOffset.Y).IsEqualTo(1000f);
        await Assert.That(rows).IsGreaterThan(40).And.IsLessThan(400);
        await Assert.That(gpu.LastFrame.Quads.Length).IsLessThan(400);
    }

    /// <summary>Checks that moving the pointer onto a bubble presents a frame with the hovered fill, and moving off it restores the fill.</summary>
    [Test]
    public async Task Moving_the_pointer_over_a_bubble_hovers_it_and_moving_off_restores_it()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, size: ChatListScrollScenario.WindowSize);
        var scenario = Open(scene);
        var before = gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray();

        var onto = scenario.Move(new Point(300f, 20f));
        var hovered = gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray();
        var off = scenario.Move(new Point(1800f, 20f));
        var after = gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray();

        await Assert.That(onto.IsPresented).IsTrue();
        await Assert.That(off.IsPresented).IsTrue();
        await Assert.That(hovered.SequenceEqual(before)).IsFalse();
        await Assert.That(after.SequenceEqual(before)).IsTrue();
    }

    /// <summary>Checks that a step without input presents no frame and allocates nothing.</summary>
    [Test]
    public async Task An_idle_step_presents_no_frame_and_allocates_nothing()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), size: ChatListScrollScenario.WindowSize);
        var scenario = Open(scene);
        scenario.Idle();
        var presented = scene.Window.Timeline.FramesPresented;

        var frames = Enumerable.Range(0, 50).Select(_ => scenario.Idle()).ToArray();

        await Assert.That(frames.Any(static frame => frame.IsPresented)).IsFalse();
        await Assert.That(frames.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0L);
        await Assert.That(scene.Window.Timeline.FramesPresented).IsEqualTo(presented);
    }

    /// <summary>Checks that the gate adds the bytes of the render thread when asked, here those of a backend that copies every frame it records.</summary>
    [Test]
    public async Task The_gate_counts_the_bytes_of_the_render_thread_when_asked()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), size: ChatListScrollScenario.WindowSize);
        var scenario = Open(scene);
        List<string> failures = [];

        var failed = ChatListScrollRun.Check(scenario, true, static _ => { }, failures.Add);

        await Assert.That(failed).IsGreaterThan(0);
        await Assert.That(failures.Any(static failure => failure.Contains("idle"))).IsFalse();
    }

    /// <summary>Checks that the gate fails when a step allocates, so it cannot pass by measuring nothing.</summary>
    [Test]
    public async Task The_gate_fails_when_the_wheel_allocates()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), size: ChatListScrollScenario.WindowSize);
        var leak = new List<byte[]>();
        var scenario = new ChatListScrollScenario(
            scene.Window,
            (position, deltaX, deltaY) =>
            {
                leak.Add(new byte[64]);
                scene.SendWheel(position, deltaX, deltaY);
            },
            position => scene.SendPointer(PointerEventKind.Move, position),
            scene.RunPendingFrames,
            new Font("Fake", 12f));
        scenario.Mount();
        scene.RenderFrames();
        List<string> failures = [];

        var failed = ChatListScrollRun.Check(scenario, false, static _ => { }, failures.Add);

        await Assert.That(failed).IsGreaterThan(0);
        await Assert.That(failures.Any(static failure => failure.Contains("wheel steps"))).IsTrue();
    }

    /// <summary>Helper: mounts the list over the window of a scene and presents its first frame.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The Scenario.</returns>
    private static ChatListScrollScenario Open(FakeFontScene scene)
    {
        var scenario = new ChatListScrollScenario(
            scene.Window,
            (position, deltaX, deltaY) => scene.SendWheel(position, deltaX, deltaY),
            position => scene.SendPointer(PointerEventKind.Move, position),
            scene.RunPendingFrames,
            new Font("Fake", 12f));
        scenario.Mount();
        scene.RenderFrames();

        return scenario;
    }
}
