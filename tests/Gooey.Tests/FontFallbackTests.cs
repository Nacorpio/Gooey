using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>
/// Tests, through the recording backend and a fake font system, that characters the font of a Text lacks are shaped
/// with fallback fonts, and that a line that mixes fonts is measured and placed correctly.
/// </summary>
/// <remarks>
/// <para>
/// At a size of 10 pixels the fake fonts measure: Latin advances 5, ascends 8 and descends 2; Han advances 10, ascends 9
/// and descends 3; Symbols advances 7.5, ascends 7 and descends 4.
/// </para>
/// </remarks>
public sealed class FontFallbackTests
{
    /// <summary>The font of the Texts, which has printable ASCII only.</summary>
    private static readonly Font _latin = new("Latin", 10f);

    /// <summary>The families of the chain the tests set, with one that is not installed first.</summary>
    private static readonly string[] _families = ["Not Installed", "Han", "Symbols"];

    /// <summary>Checks that a mixed line inside another Element is placed from it, keeps its shared baseline, and follows it when it moves.</summary>
    [Test]
    public async Task A_nested_mixed_line_is_placed_from_its_parent_and_follows_it()
    {
        using var scene = new Scene();
        var parent = scene.Window.AddGroup();
        parent.Position = new Point(30f, 20f);
        parent.AddText(new Point(1f, 2f), "a中", _latin, Color.Black);
        scene.RenderFrames();
        var before = Places(scene);

        parent.Position = new Point(100f, 40f);
        scene.RenderFrames();

        await Assert.That(before).IsEqualTo("31,31 36,31");
        await Assert.That(Places(scene)).IsEqualTo("101,51 106,51");
    }

    /// <summary>Helper: lists where each glyph of the last frame is drawn.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The pen positions, in draw order.</returns>
    private static string Places(Scene scene) =>
        string.Join(' ', scene.Gpu.LastFrame.Glyphs.Span.ToArray().Select(static glyph => $"{glyph.X},{glyph.Y}"));

    /// <summary>Checks that each stretch of characters the font lacks is drawn from the first fallback font that has them, in a Glyph Run of its own.</summary>
    [Test]
    public async Task Characters_the_font_lacks_are_drawn_from_fallback_fonts()
    {
        using var scene = new Scene();

        scene.Window.AddText(new Point(0f, 0f), "ab中文cd★", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Runs()).IsEqualTo("Latin:ab Han:中文 Latin:cd Symbols:★");
    }

    /// <summary>Checks that the runs of a mixed line sit on one baseline, below the tallest ascender, and advance across their fonts from the origin.</summary>
    [Test]
    public async Task The_runs_of_a_mixed_line_share_one_baseline_and_follow_each_other()
    {
        using var scene = new Scene();

        scene.Window.AddText(new Point(4f, 6f), "ab中文cd★", _latin, Color.Black);
        scene.RenderFrames();

        var glyphs = scene.Gpu.LastFrame.Glyphs.Span.ToArray();
        await Assert.That(string.Join(' ', glyphs.Select(static glyph => FormattableString.Invariant($"{glyph.X}")))).IsEqualTo("4 9 14 24 34 39 44");
        await Assert.That(glyphs.All(static glyph => glyph.Y == 15f)).IsTrue();
    }

    /// <summary>Checks that a line that mixes fonts is as wide as its advances together, and as tall as the tallest ascender and the deepest descender of its fonts.</summary>
    [Test]
    public async Task A_mixed_line_is_measured_with_every_font_it_uses()
    {
        using var scene = new Scene();

        var text = scene.Window.AddText(new Point(4f, 6f), "ab中文cd★", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(text.Bounds).IsEqualTo(new Rect(4f, 6f, 47.5f, 13f));
    }

    /// <summary>Checks that the bounds of a Text read before its first frame already measure its fallback fonts.</summary>
    [Test]
    public async Task Bounds_read_before_a_frame_include_the_fallback_fonts()
    {
        using var scene = new Scene();

        var text = scene.Window.AddText(new Point(0f, 0f), "a中", _latin, Color.Black);

        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 15f, 12f));
    }

    /// <summary>Checks that a line drawn from a fallback font alone keeps the room of the font of the Text.</summary>
    [Test]
    public async Task A_line_of_fallback_characters_is_no_shorter_than_the_font_of_the_text()
    {
        using var scene = new Scene();

        var text = scene.Window.AddText(new Point(0f, 0f), "★", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 7.5f, 12f));
        await Assert.That(scene.Gpu.LastFrame.Glyphs.Span[0].Y).IsEqualTo(8f);
        await Assert.That(scene.Runs()).IsEqualTo("Symbols:★");
    }

    /// <summary>Checks that a Text whose font has every character is shaped in one call for each word and no fallback is looked for.</summary>
    [Test]
    public async Task A_text_that_needs_no_fallback_is_shaped_once_for_each_word_and_looks_for_none()
    {
        using var scene = new Scene();
        var strategy = new RecordingStrategy(_families);
        scene.Window.FontFallback = strategy;

        var text = scene.Window.AddText(new Point(0f, 0f), "plain text", _latin, Color.Black);
        scene.RenderFrames();
        var calls = scene.Fonts.ShapeCalls;

        text.Content = "other text";
        scene.RenderFrames();

        await Assert.That(scene.Fonts.ShapeCalls - calls).IsEqualTo(2);
        await Assert.That(scene.Fonts.GlyphQuestions).IsEqualTo(0);
        await Assert.That(strategy.Clusters).IsEmpty();
        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 50f, 10f));
        await Assert.That(scene.Runs()).IsEqualTo("Latin:other text");
    }

    /// <summary>Checks that a character no font has is drawn as the missing-glyph box of the font of the Text.</summary>
    [Test]
    public async Task A_character_no_font_has_stays_with_the_font_of_the_text()
    {
        using var scene = new Scene();

        scene.Window.AddText(new Point(0f, 0f), "ab中", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Runs()).IsEqualTo("Latin:a?b Han:中");
    }

    /// <summary>Checks that an app replaces the chain, and that its fonts are tried in the order it gives them.</summary>
    [Test]
    public async Task An_app_replaces_the_chain_and_its_order()
    {
        using var scene = new Scene();
        scene.Window.FontFallback = new FontFallbackChain(["Kanji", "Han"]);

        scene.Window.AddText(new Point(0f, 0f), "中文", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Runs()).IsEqualTo("Kanji:中 Han:文");
    }

    /// <summary>Checks that an empty chain turns fallback off.</summary>
    [Test]
    public async Task An_empty_chain_turns_fallback_off()
    {
        using var scene = new Scene();
        scene.Window.FontFallback = new FontFallbackChain([]);

        scene.Window.AddText(new Point(0f, 0f), "a中", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Runs()).IsEqualTo("Latin:a?");
    }

    /// <summary>Checks that an app's own strategy is asked about the cluster and the font, and decides the families.</summary>
    [Test]
    public async Task An_app_decides_the_families_with_its_own_strategy()
    {
        using var scene = new Scene();
        var strategy = new RecordingStrategy(["Kanji"]);
        scene.Window.FontFallback = strategy;

        scene.Window.AddText(new Point(0f, 0f), "a中b", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(string.Join(", ", strategy.Clusters)).IsEqualTo("Latin 中");
        await Assert.That(scene.Runs()).IsEqualTo("Latin:a Kanji:中 Latin:b");
    }

    /// <summary>Checks that the fonts found for a character are kept, so reshaping asks the strategy nothing.</summary>
    [Test]
    public async Task A_character_is_looked_for_once()
    {
        using var scene = new Scene();
        var strategy = new RecordingStrategy(_families);
        scene.Window.FontFallback = strategy;
        var text = scene.Window.AddText(new Point(0f, 0f), "中a中", _latin, Color.Black);
        scene.RenderFrames();
        var questions = scene.Fonts.GlyphQuestions;

        text.Content = "a中中a";
        scene.RenderFrames();

        await Assert.That(strategy.Clusters.Count).IsEqualTo(1);
        await Assert.That(scene.Fonts.GlyphQuestions).IsEqualTo(questions);
        await Assert.That(scene.Runs()).IsEqualTo("Latin:a Han:中中 Latin:a");
    }

    /// <summary>Checks that setting another chain reshapes every Text and presents one frame.</summary>
    [Test]
    public async Task Setting_another_chain_reshapes_every_text()
    {
        using var scene = new Scene();
        scene.Window.AddText(new Point(0f, 0f), "中", _latin, Color.Black);
        scene.Window.AddText(new Point(0f, 20f), "文", _latin, Color.Black);
        scene.RenderFrames();

        scene.Window.FontFallback = new FontFallbackChain(["Kanji", "Han"]);
        scene.RenderFrames();

        await Assert.That(scene.Window.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(scene.Window.Timeline.TryGetLatest(out var frame) && frame.ShapedTextElements == 2).IsTrue();
        await Assert.That(scene.Runs()).IsEqualTo("Kanji:中 Han:文");
    }

    /// <summary>Checks that setting the chain a window already has presents no frame.</summary>
    [Test]
    public async Task Setting_the_same_chain_presents_no_frame()
    {
        using var scene = new Scene();
        scene.Window.AddText(new Point(0f, 0f), "中", _latin, Color.Black);
        scene.RenderFrames();

        scene.Window.FontFallback = scene.Window.FontFallback;
        scene.RenderFrames();

        await Assert.That(scene.Window.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that the chain is changed on the UI thread only, and never to nothing.</summary>
    [Test]
    public async Task The_chain_is_set_on_the_ui_thread_and_is_never_null()
    {
        using var scene = new Scene();
        var window = scene.Window;
        Exception? failure = null;

        var thread = new Thread(() => failure = Record(() => window.FontFallback = new FontFallbackChain([])));
        thread.Start();
        thread.Join();

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(() => window.FontFallback = null!).Throws<ArgumentNullException>();
    }

    /// <summary>Checks that a letter and its combining mark are drawn from one font, even when the font of the Text has the letter.</summary>
    [Test]
    public async Task A_grapheme_cluster_is_drawn_from_one_font()
    {
        using var scene = new Scene();
        scene.Window.FontFallback = new FontFallbackChain(["Marks"]);

        scene.Window.AddText(new Point(0f, 0f), "xáx", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Runs()).IsEqualTo("Latin:x Marks:á Latin:x");
    }

    /// <summary>Checks that a cluster no font has whole is drawn from a font that has its first character.</summary>
    [Test]
    public async Task A_cluster_no_font_has_whole_goes_to_a_font_with_its_first_character()
    {
        using var scene = new Scene();

        scene.Window.AddText(new Point(0f, 0f), "中́", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Gpu.LastFrame.GlyphRuns.Length).IsEqualTo(1);
        await Assert.That(scene.Gpu.LastFrame.GlyphRuns.Span[0].Face.Family).IsEqualTo("Han");
        await Assert.That(scene.Gpu.LastFrame.GlyphRuns.Span[0].Count).IsEqualTo(2);
    }

    /// <summary>Checks that characters that only steer shaping, such as variation selectors and joiners, do not decide the font.</summary>
    [Test]
    public async Task Selectors_and_joiners_do_not_decide_the_font()
    {
        using var scene = new Scene();

        scene.Window.AddText(new Point(0f, 0f), "★️中‍", _latin, Color.Black);
        scene.RenderFrames();

        var families = scene.Gpu.LastFrame.GlyphRuns.Span.ToArray().Select(static run => run.Face.Family);
        await Assert.That(string.Join(' ', families)).IsEqualTo("Symbols Han");
    }

    /// <summary>Checks that control characters, which no font draws, look for no fallback.</summary>
    [Test]
    public async Task Control_characters_look_for_no_fallback()
    {
        using var scene = new Scene();
        var strategy = new RecordingStrategy(_families);
        scene.Window.FontFallback = strategy;

        scene.Window.AddText(new Point(0f, 0f), "a\tb", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(strategy.Clusters).IsEmpty();
        await Assert.That(scene.Gpu.LastFrame.GlyphRuns.Length).IsEqualTo(1);
    }

    /// <summary>Checks that a line whose first letter is written from right to left places its runs from right to left.</summary>
    [Test]
    public async Task A_right_to_left_line_places_its_runs_from_right_to_left()
    {
        using var scene = new Scene();
        scene.Window.FontFallback = new FontFallbackChain(["Hebrew"]);

        scene.Window.AddText(new Point(0f, 0f), "אב 12", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Runs()).IsEqualTo("Latin:12  Hebrew:אב");
    }

    /// <summary>Checks that every run of a mixed Text stays at its place among the Boxes, and takes its color.</summary>
    [Test]
    public async Task Every_run_of_a_mixed_text_draws_at_its_place_among_the_boxes()
    {
        using var scene = new Scene();

        scene.Window.AddBox(new Rect(0f, 0f, 50f, 20f), Color.White);
        var text = scene.Window.AddText(new Point(0f, 0f), "a中★", _latin, Color.Black);
        scene.Window.AddBox(new Rect(20f, 0f, 50f, 20f), Color.White);
        scene.Window.AddText(new Point(0f, 40f), "z", _latin, Color.Black);
        scene.RenderFrames();
        text.Color = new Color(1f, 0f, 0f);
        scene.RenderFrames();

        var runs = scene.Gpu.LastFrame.GlyphRuns.Span.ToArray();
        await Assert.That(string.Join(' ', runs.Select(static run => run.QuadIndex))).IsEqualTo("1 1 1 2");
        await Assert.That(runs.Take(3).All(static run => run.Color == new Color(1f, 0f, 0f))).IsTrue();
        await Assert.That(scene.Runs()).IsEqualTo("Latin:a Han:中 Symbols:★ Latin:z");
    }

    /// <summary>Checks that the Damage covers the ink of fallback fonts that reaches below the line of the font of the Text, when it appears and when it goes.</summary>
    [Test]
    public async Task Damage_covers_the_ink_of_fallback_fonts()
    {
        using var scene = new Scene();
        var text = scene.Window.AddText(new Point(10f, 10f), "a", _latin, Color.Black);
        scene.RenderFrames();

        text.Content = "a★";
        scene.RenderFrames();
        var appeared = scene.Gpu.LastFrame.Damage.ToArray();
        var covered = scene.Gpu.LastFrame.GlyphRuns.Span[^1].Bounds;
        text.Content = "a";
        scene.RenderFrames();
        var gone = scene.Gpu.LastFrame.Damage.ToArray();

        // The baseline is at 18, and the star reaches from 11 to 22 and from 15 to 22.5 across.
        var ink = new PixelRect(15, 11, 8, 11);
        await Assert.That(appeared.Any(region => Holds(region, ink))).IsTrue();
        await Assert.That(Holds(covered, ink)).IsTrue();
        await Assert.That(gone.Any(region => Holds(region, ink))).IsTrue();
    }

    /// <summary>Checks that Texts that stop needing fallback, or are removed, leave no runs behind.</summary>
    [Test]
    public async Task Texts_that_lose_their_fallback_characters_or_are_removed_leave_no_runs()
    {
        using var scene = new Scene();
        var first = scene.Window.AddText(new Point(0f, 0f), "a中★", _latin, Color.Black);
        var second = scene.Window.AddText(new Point(0f, 20f), "★中a", _latin, Color.Black);
        scene.RenderFrames();

        first.Content = "abc";
        scene.RenderFrames();
        var afterChange = scene.Runs();
        second.Remove();
        scene.RenderFrames();
        var afterRemoval = scene.Runs();
        scene.Window.AddText(new Point(0f, 20f), "z", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(afterChange).IsEqualTo("Latin:abc Symbols:★ Han:中 Latin:a");
        await Assert.That(afterRemoval).IsEqualTo("Latin:abc");
        await Assert.That(scene.Runs()).IsEqualTo("Latin:abc Latin:z");
    }

    /// <summary>Helper: gets whether a region holds every pixel of another.</summary>
    /// <param name="region">The region.</param>
    /// <param name="pixels">The pixels.</param>
    /// <returns><see langword="true"/> when none of the pixels is outside the region.</returns>
    private static bool Holds(PixelRect region, PixelRect pixels) =>
        region.X <= pixels.X && region.Y <= pixels.Y && region.Right >= pixels.Right && region.Bottom >= pixels.Bottom;

    /// <summary>Helper: runs an action and gets what it threw.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or <see langword="null"/> when it threw none.</returns>
    private static Exception? Record(Action action)
    {
        try
        {
            action();

            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>A headless window on the recording backend with the fake fonts.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The platform of the window.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>Opens a window whose chain is <see cref="_families"/>.</summary>
        public Scene()
        {
            _platform = new HeadlessPlatform { Fonts = Fonts };
            Window = new Window(_platform, Gpu, new WindowOptions("Fallback", new PixelSize(200, 100))) { FontFallback = new FontFallbackChain(_families) };
        }

        /// <summary>Gets the fake fonts.</summary>
        public FakeFontSystem Fonts { get; } = new FakeFontSystem()
            .Install("Latin", static c => c is >= 0x20 and < 0x7F, 500, 800, -200)
            .Install("Han", static c => c is >= 0x4E00 and <= 0x9FFF, 1000, 900, -300)
            .Install("Symbols", static c => c is 0x2605, 750, 700, -400)
            .Install("Kanji", static c => c is 0x4E2D, 1000, 900, -300)
            .Install("Marks", static c => c is 'a' or 0x301, 500, 800, -200)
            .Install("Hebrew", static c => c is >= 0x5D0 and <= 0x5EA, 600, 800, -200);

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Runs the requested frame and waits until it is presented.</summary>
        public void RenderFrames()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <summary>Describes the Glyph Runs of the last frame as the family and the characters of each, with <c>?</c> for the missing glyph.</summary>
        /// <returns>The runs, in draw order, separated by spaces.</returns>
        public string Runs()
        {
            var frame = Gpu.LastFrame;
            var glyphs = frame.Glyphs.Span.ToArray();

            return string.Join(' ', frame.GlyphRuns.Span.ToArray().Select(run =>
                run.Face.Family + ":" + string.Concat(glyphs.Skip(run.Start).Take(run.Count).Select(static glyph => glyph.Id == 0 ? '?' : (char)glyph.Id))));
        }

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();
    }

    /// <summary>A strategy that gives the same families for every cluster and keeps what it was asked.</summary>
    /// <param name="families">The families.</param>
    private sealed class RecordingStrategy(string[] families) : IFontFallbackStrategy
    {
        /// <summary>Gets the family of the font and the cluster of each question.</summary>
        public List<string> Clusters { get; } = [];

        /// <inheritdoc/>
        public IReadOnlyList<string> SelectFamilies(ReadOnlySpan<char> cluster, FontFace face)
        {
            Clusters.Add($"{face.Family} {cluster.ToString()}");

            return families;
        }
    }
}
