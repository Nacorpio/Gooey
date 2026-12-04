using System.Runtime.Versioning;
using Gooey;
using Gooey.Rendering;
using Gooey.Scenarios;
using Gooey.Testing;

/// <summary>Tests the exact gates of the token stream Scenario: its tokens and frames, what each frame redraws and what it allocates.</summary>
public sealed class TokenStreamScenarioTests
{
    /// <summary>Checks that a second of the stream writes 100 tokens, each presented by its own frame, the same way every run.</summary>
    [Test]
    public async Task A_second_of_streaming_presents_one_frame_for_each_of_its_100_tokens()
    {
        var first = RunASecond();
        var second = RunASecond();

        await Assert.That(first.Sum(static tick => tick.NewTokens)).IsEqualTo(100);
        await Assert.That(first.Count(static tick => tick is { NewTokens: 1, IsPresented: true })).IsEqualTo(100);
        await Assert.That(Shape(second)).IsEqualTo(Shape(first));
    }

    /// <summary>Checks that the window of the Scenario is dense.</summary>
    [Test]
    public async Task The_window_of_the_scenario_is_dense()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 100);

        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Quads.Length + gpu.LastFrame.GlyphRuns.Length).IsGreaterThan(1400);
    }

    /// <summary>Checks that a frame with a new token shapes only the streaming Text and redraws only the band that holds it.</summary>
    [Test]
    public async Task A_new_token_shapes_only_the_streaming_text_and_damages_only_its_band()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 100);
        headless.RenderFrames();
        var start = gpu.LastFrame;

        List<TokenStreamTick> ticks = [];
        var isInTheBand = true;
        for (var i = 0; i < TokenStreamScenario.TicksPerSecond; i++)
        {
            var tick = scenario.Tick();
            ticks.Add(tick);
            if (tick.IsPresented)
                isInTheBand &= gpu.LastFrame.Damage.ToArray().All(static region => region.Bottom <= TokenStreamScenario.BandHeight);
        }

        var end = gpu.LastFrame;
        await Assert.That(ticks.Where(static tick => tick.NewTokens > 0).All(static tick => tick.ShapedTextElements == 1)).IsTrue();
        await Assert.That(ticks.Where(static tick => tick.NewTokens == 0).All(static tick => tick.ShapedTextElements == 0)).IsTrue();
        await Assert.That(isInTheBand).IsTrue();
        await Assert.That(OutsideTheBand(end).SequenceEqual(OutsideTheBand(start))).IsTrue();
    }

    /// <summary>Checks that a frame without a new token allocates nothing on either thread.</summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task A_frame_without_a_new_token_allocates_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 400);
        for (var i = 0; i < 240; i++)
            scenario.Tick();

        List<TokenStreamTick> ticks = [];
        for (var i = 0; i < 240; i++)
            ticks.Add(scenario.Tick());

        var without = ticks.Where(static tick => tick.NewTokens == 0).ToArray();
        await Assert.That(without.Any(static tick => tick.IsPresented)).IsTrue();
        await Assert.That(without.Sum(static tick => tick.AllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Checks that a growing reply allocates only now and then, when the room for its glyphs runs out, and not for every token.</summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task A_growing_reply_allocates_only_when_the_room_for_its_glyphs_runs_out()
    {
        using var headless = HeadlessWindow.OpenOnWarp(TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 600);
        for (var i = 0; i < 240; i++)
            scenario.Tick();

        List<TokenStreamTick> ticks = [];
        for (var i = 0; i < 480; i++)
            ticks.Add(scenario.Tick());

        await Assert.That(ticks.Count(static tick => tick.NewTokens > 0)).IsEqualTo(400);
        await Assert.That(ticks.Count(static tick => tick.AllocatedBytes > 0)).IsLessThanOrEqualTo(8);
    }

    /// <summary>Helper: runs the first second of the stream in a window of its own.</summary>
    /// <returns>The ticks.</returns>
    private static List<TokenStreamTick> RunASecond()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 100);
        headless.RenderFrames();

        List<TokenStreamTick> ticks = [];
        for (var i = 0; i < TokenStreamScenario.TicksPerSecond; i++)
            ticks.Add(scenario.Tick());

        return ticks;
    }

    /// <summary>Helper: lists what each tick did, leaving out its timing and allocations.</summary>
    /// <param name="ticks">The ticks.</param>
    /// <returns>One entry for each tick.</returns>
    private static string Shape(List<TokenStreamTick> ticks) =>
        string.Join(' ', ticks.Select(static tick => $"{tick.NewTokens}/{tick.IsPresented}/{tick.ShapedTextElements}"));

    /// <summary>Helper: lists the quads of a frame below the band of the streaming Text.</summary>
    /// <param name="packet">The frame.</param>
    /// <returns>The quads.</returns>
    private static Quad[] OutsideTheBand(FramePacket packet) =>
        [.. packet.Quads.ToArray().Where(static quad => quad.Bounds.Y >= TokenStreamScenario.BandHeight)];
}
