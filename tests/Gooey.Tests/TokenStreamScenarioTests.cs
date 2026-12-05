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

    /// <summary>Checks that a frame with a new token shapes only the streaming Text and redraws only the area that holds it.</summary>
    [Test]
    public async Task A_new_token_shapes_only_the_streaming_text_and_damages_only_its_area()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 100);
        headless.RenderFrames();
        var start = gpu.LastFrame;

        List<TokenStreamTick> ticks = [];
        var isInPlace = true;
        for (var i = 0; i < TokenStreamScenario.TicksPerSecond; i++)
        {
            var tick = scenario.Tick();
            ticks.Add(tick);
            if (tick.IsPresented)
                isInPlace &= gpu.LastFrame.Damage.ToArray().All(static region => region.Right <= TokenStreamScenario.ReplyAreaWidth || region.Bottom <= TokenStreamScenario.CaretBandHeight);
        }

        var end = gpu.LastFrame;
        await Assert.That(ticks.Where(static tick => tick.NewTokens > 0).All(static tick => tick.ShapedTextElements == 1)).IsTrue();
        await Assert.That(ticks.Where(static tick => tick.NewTokens == 0).All(static tick => tick.ShapedTextElements == 0)).IsTrue();
        await Assert.That(isInPlace).IsTrue();
        await Assert.That(Cards(end).SequenceEqual(Cards(start))).IsTrue();
    }

    /// <summary>Checks that the reply wraps, grows downward to the end of the stream, pushes the bar after it and stays inside the window.</summary>
    [Test]
    public async Task The_reply_wraps_and_pushes_what_follows_it_down_within_the_window()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 1200);

        List<float> bars = [];
        for (var i = 0; i < 12 * TokenStreamScenario.TicksPerSecond; i++)
        {
            if (scenario.Tick().IsPresented)
                bars.Add(Bar(gpu.LastFrame).Y);
        }

        var lines = Reply(gpu.LastFrame).Select(static glyph => glyph.Y).Distinct().Count();
        await Assert.That(scenario.TokensWritten).IsEqualTo(1200);
        await Assert.That(lines).IsGreaterThan(35);
        await Assert.That(bars.Zip(bars.Skip(1)).All(static pair => pair.Second >= pair.First)).IsTrue();
        await Assert.That(bars[^1]).IsGreaterThan(600f).And.IsLessThan(TokenStreamScenario.WindowSize.Height - 11f);
        await Assert.That(Reply(gpu.LastFrame).Max(static glyph => glyph.X)).IsLessThan((float)TokenStreamScenario.ReplyAreaWidth - 8f);
    }

    /// <summary>Checks that a token on a long reply redraws only the lines it changes and the bar it pushes, not the lines above.</summary>
    [Test]
    public async Task A_token_at_the_end_of_a_long_reply_redraws_only_its_last_lines()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, TokenStreamScenario.WindowSize);
        using var scenario = new TokenStreamScenario(headless, 1200);
        for (var i = 0; i < 6 * TokenStreamScenario.TicksPerSecond; i++)
            scenario.Tick();

        List<int> tops = [];
        for (var i = 0; i < TokenStreamScenario.TicksPerSecond; i++)
        {
            var bar = Bar(gpu.LastFrame).Y;
            var tick = scenario.Tick();
            if (tick.NewTokens > 0)
                tops.AddRange(gpu.LastFrame.Damage.ToArray().Where(static region => region.Right <= TokenStreamScenario.ReplyAreaWidth).Select(region => (int)bar - region.Y));
        }

        // A line of the reply is about 16 pixels high, so three of them end well within 70 pixels above the bar.
        await Assert.That(tops.Count).IsGreaterThan(0);
        await Assert.That(tops.Max()).IsLessThan(70);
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

    /// <summary>Helper: lists the quads of the cards, right of the area of the reply and below the caret.</summary>
    /// <param name="packet">The frame.</param>
    /// <returns>The quads.</returns>
    private static Quad[] Cards(FramePacket packet) =>
        [.. packet.Quads.ToArray().Where(static quad => quad.Bounds.X >= TokenStreamScenario.ReplyAreaWidth && quad.Bounds.Y >= TokenStreamScenario.CaretBandHeight)];

    /// <summary>Helper: finds the bar that follows the reply.</summary>
    /// <param name="packet">The frame.</param>
    /// <returns>Its rectangle.</returns>
    private static Rect Bar(FramePacket packet) => packet.Quads.ToArray().Single(static quad => quad.Color == TokenStreamScenario.FollowerColor).Bounds;

    /// <summary>Helper: lists the glyphs of the reply.</summary>
    /// <param name="packet">The frame.</param>
    /// <returns>The glyphs.</returns>
    private static Glyph[] Reply(FramePacket packet) =>
        [.. packet.GlyphRuns.ToArray().Where(static run => run.Size == 12f).SelectMany(run => packet.Glyphs.Slice(run.Start, run.Count).ToArray())];
}
