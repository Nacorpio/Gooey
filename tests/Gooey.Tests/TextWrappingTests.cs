using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests, through the recording backend and a fake font system, that a Text that does not fit its width breaks into lines.</summary>
/// <remarks>
/// <para>
/// At a size of 10 pixels every glyph of the fake Latin font advances 5, and a line ascends 8 and descends 2, so a line
/// is 10 high and a width of 40 holds eight characters.
/// </para>
/// </remarks>
public sealed class TextWrappingTests
{
    /// <summary>The font of the Texts, which has every character from the space to the end of Latin-1.</summary>
    private static readonly Font _latin = new("Latin", 10f);

    /// <summary>Checks that a Text under a layout breaks at spaces to the width it is given, and places each line below the one before.</summary>
    [Test]
    public async Task A_text_breaks_into_lines_at_spaces_to_the_width_a_layout_gives_it()
    {
        using var scene = new Scene();
        var column = scene.Column(40f);

        column.AddText(default, "aaa bbb ccc", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:aaa bbb  | 18:ccc");
        await Assert.That(scene.Pens()).IsEqualTo("0 5 10 15 20 25 30 35 | 0 5 10");
    }

    /// <summary>Checks that a wrapped Text is as high as its lines and pushes what follows it down.</summary>
    [Test]
    public async Task A_wrapped_text_takes_the_height_of_its_lines_and_pushes_what_follows()
    {
        using var scene = new Scene();
        var column = scene.Column(40f);
        var text = column.AddText(default, "aaa bbb ccc ddd eee", _latin, Color.Black);
        var after = column.AddBox(new Rect(0f, 0f, 0f, 4f), Color.Black);

        scene.RenderFrames();

        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 40f, 30f));
        await Assert.That(after.LayoutBounds).IsEqualTo(new Rect(0f, 30f, 40f, 4f));
    }

    /// <summary>Checks that a Text a layout does not stretch is as wide as its longest line, without the spaces that end it.</summary>
    [Test]
    public async Task A_text_that_is_not_stretched_is_as_wide_as_its_longest_line()
    {
        using var scene = new Scene();
        var column = scene.Column(48f, LayoutAlignment.Start);

        var text = column.AddText(default, "aaaa bb cccc", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:aaaa bb  | 18:cccc");
        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 35f, 20f));
    }

    /// <summary>Checks that a Text without a layout above it stays as wide as its content.</summary>
    [Test]
    public async Task A_text_that_no_layout_places_does_not_wrap()
    {
        using var scene = new Scene();

        var text = scene.Window.AddText(new Point(2f, 3f), "aaa bbb ccc ddd eee fff ggg hhh", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(text.Bounds).IsEqualTo(new Rect(2f, 3f, 155f, 10f));
    }

    /// <summary>Checks that a line ends at every explicit line break, with or without a layout, and that the break itself draws nothing.</summary>
    /// <param name="content">The text.</param>
    /// <param name="lines">The lines drawn.</param>
    /// <param name="height">The height of the Text.</param>
    [Test]
    [Arguments("ab\ncd", "8:ab | 18:cd", 20f)]
    [Arguments("ab\r\ncd", "8:ab | 18:cd", 20f)]
    [Arguments("ab\rcd", "8:ab | 18:cd", 20f)]
    [Arguments("ab\u2028cd", "8:ab | 18:cd", 20f)]
    [Arguments("ab\n\ncd", "8:ab | 28:cd", 30f)]
    [Arguments("ab\n", "8:ab", 20f)]
    [Arguments("\nab", "18:ab", 20f)]
    [Arguments("", "", 10f)]
    public async Task A_line_ends_at_every_explicit_line_break(string content, string lines, float height)
    {
        using var scene = new Scene();

        var text = scene.Window.AddText(default, content, _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo(lines);
        await Assert.That(text.Bounds.Height).IsEqualTo(height);
    }

    /// <summary>Checks that a word wider than the Text moves to a line of its own and is broken there between characters.</summary>
    [Test]
    public async Task A_word_that_does_not_fit_alone_is_broken_between_its_characters()
    {
        using var scene = new Scene();
        var column = scene.Column(20f);

        column.AddText(default, "a bcdefghij k", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:a  | 18:bcde | 28:fghi | 38:j k");
    }

    /// <summary>Checks that a word that does not fit is never broken inside a grapheme cluster, such as a letter with its combining marks or a joined emoji.</summary>
    [Test]
    public async Task A_word_is_never_broken_inside_a_grapheme_cluster()
    {
        using var scene = new Scene();
        var column = scene.Column(10f);

        column.AddText(default, "e\u0301\u0301e\u0301\u0301\U0001F469\u200d\U0001F4BB", _latin, Color.Black);
        scene.RenderFrames();

        var counts = scene.Gpu.LastFrame.Glyphs.Span.ToArray().GroupBy(static glyph => glyph.Y).Select(static line => line.Count());
        await Assert.That(string.Join(' ', counts)).IsEqualTo("3 3 3");
    }

    /// <summary>Checks that a width narrower than any character still draws one character on each line.</summary>
    [Test]
    public async Task A_width_that_holds_no_character_draws_one_on_each_line()
    {
        using var scene = new Scene();
        var column = scene.Column(1f);

        column.AddText(default, "abc", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:a | 18:b | 28:c");
    }

    /// <summary>Checks that a Text set to stay on one line neither wraps nor ends a line at a line break, which it draws as a space.</summary>
    [Test]
    public async Task A_text_set_to_stay_on_one_line_draws_line_breaks_as_spaces()
    {
        using var scene = new Scene();
        var column = scene.Column(20f);
        var text = column.AddText(default, "aaa\r\nbbb\tccc", _latin, Color.Black);

        text.Wrapping = TextWrapping.SingleLine;
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:aaa bbb ccc");
        await Assert.That(text.Bounds.Height).IsEqualTo(10f);
    }

    /// <summary>Checks that setting a Text back to wrap breaks it into lines again.</summary>
    [Test]
    public async Task Setting_a_text_to_wrap_again_breaks_its_lines()
    {
        using var scene = new Scene();
        var column = scene.Column(20f);
        var text = column.AddText(default, "aaa bbb", _latin, Color.Black);
        text.Wrapping = TextWrapping.SingleLine;
        scene.RenderFrames();

        text.Wrapping = TextWrapping.Wrap;
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:aaa  | 18:bbb");
        await Assert.That(text.Bounds.Height).IsEqualTo(20f);
    }

    /// <summary>Checks that a wrapping that is no value of <see cref="TextWrapping"/> is refused.</summary>
    [Test]
    public async Task A_wrapping_that_is_no_wrapping_is_refused()
    {
        using var scene = new Scene();
        var text = scene.Window.AddText(default, "ab", _latin, Color.Black);

        await Assert.That(() => text.Wrapping = (TextWrapping)7).Throws<ArgumentOutOfRangeException>();
        await Assert.That(text.Wrapping).IsEqualTo(TextWrapping.Wrap);
    }

    /// <summary>Checks that a new width breaks the lines again without shaping any word again.</summary>
    [Test]
    public async Task A_new_width_breaks_the_lines_again_without_shaping_again()
    {
        using var scene = new Scene();
        var column = scene.Column(40f);
        column.AddText(default, "aaa bbb ccc ddd", _latin, Color.Black);
        scene.RenderFrames();
        var calls = scene.Fonts.ShapeCalls;

        column.Bounds = new Rect(0f, 0f, 60f, 300f);
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:aaa bbb ccc  | 18:ddd");
        await Assert.That(scene.Fonts.ShapeCalls).IsEqualTo(calls);
    }

    /// <summary>Checks that appending to a long Text shapes only the words at its end.</summary>
    [Test]
    public async Task Appending_to_a_text_shapes_only_the_words_at_its_end()
    {
        using var scene = new Scene();
        var column = scene.Column(40f);
        var text = column.AddText(default, "aaa bbb ccc ddd eee fff", _latin, Color.Black);
        scene.RenderFrames();
        var calls = scene.Fonts.ShapeCalls;

        text.Content += " ggg";
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:aaa bbb  | 18:ccc ddd  | 28:eee fff  | 38:ggg");
        await Assert.That(scene.Fonts.ShapeCalls - calls).IsEqualTo(2);
    }

    /// <summary>Checks that a Text changed by appending draws the same as one given the whole content at once.</summary>
    [Test]
    public async Task A_text_that_grew_draws_as_one_given_its_whole_content()
    {
        const string Content = "It is a well-known fact (1,000 times) that unbreakablyverylongwords\nand \u05d0\u05d1 \u05d2 do break.";
        using var grown = new Scene();
        var text = grown.Column(55f).AddText(default, "", _latin, Color.Black);
        using var whole = new Scene();
        whole.Column(55f).AddText(default, Content, _latin, Color.Black);

        for (var length = 1; length <= Content.Length; length++)
        {
            text.Content = Content[..length];
            grown.RenderFrames();
        }

        whole.RenderFrames();

        await Assert.That(grown.Places()).IsEqualTo(whole.Places());
    }

    /// <summary>Checks that a Text whose beginning changes is broken into lines again.</summary>
    [Test]
    public async Task Changing_the_beginning_of_a_text_breaks_its_lines_again()
    {
        using var scene = new Scene();
        var text = scene.Column(40f).AddText(default, "aaa bbb ccc", _latin, Color.Black);
        scene.RenderFrames();

        text.Content = "aaaaaa bbb ccc";
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:aaaaaa  | 18:bbb ccc");
    }

    /// <summary>Checks that appending to a wrapped Text damages only the lines that changed.</summary>
    [Test]
    public async Task Appending_to_a_wrapped_text_damages_only_the_lines_that_changed()
    {
        using var scene = new Scene();
        var text = scene.Column(40f).AddText(default, "aaa bbb ccc ddd eee", _latin, Color.Black);
        scene.RenderFrames();

        text.Content += " f";
        scene.RenderFrames();

        var regions = scene.Gpu.LastFrame.Damage.Span.ToArray();
        await Assert.That(regions.Length).IsGreaterThan(0);
        await Assert.That(regions.Min(static region => region.Y)).IsEqualTo(18);
        await Assert.That(regions.Max(static region => region.Bottom)).IsEqualTo(32);
    }

    /// <summary>Checks that a Text that shrinks damages the lines it no longer has.</summary>
    [Test]
    public async Task A_text_that_loses_a_line_damages_where_the_line_was()
    {
        using var scene = new Scene();
        var text = scene.Column(40f).AddText(default, "aaa bbb ccc ddd eee", _latin, Color.Black);
        scene.RenderFrames();

        text.Content = "aaa bbb ccc ddd ";
        scene.RenderFrames();

        var regions = scene.Gpu.LastFrame.Damage.Span.ToArray();
        await Assert.That(regions.Min(static region => region.Y)).IsEqualTo(18);
        await Assert.That(regions.Max(static region => region.Bottom)).IsEqualTo(32);
    }

    /// <summary>Checks that a new color redraws every line.</summary>
    [Test]
    public async Task A_new_color_damages_every_line()
    {
        using var scene = new Scene();
        var text = scene.Column(40f).AddText(default, "aaa bbb ccc ddd eee", _latin, Color.Black);
        scene.RenderFrames();

        text.Color = Color.White;
        scene.RenderFrames();

        var regions = scene.Gpu.LastFrame.Damage.Span.ToArray();
        await Assert.That(regions.Min(static region => region.Y)).IsEqualTo(0);
        await Assert.That(regions.Max(static region => region.Bottom)).IsEqualTo(32);
    }

    /// <summary>Checks that each line is a Glyph Run of its own for each font it uses, which covers the pixels of that line.</summary>
    [Test]
    public async Task Each_line_is_a_glyph_run_that_covers_its_pixels()
    {
        using var scene = new Scene();

        scene.Column(20f).AddText(default, "ab \u4e2d cd", _latin, Color.Black);
        scene.RenderFrames();

        var runs = scene.Gpu.LastFrame.GlyphRuns.Span.ToArray();
        await Assert.That(string.Join(' ', runs.Select(static run => $"{run.Face.Family}:{run.Count}"))).IsEqualTo("Latin:3 Han:1 Latin:1 Latin:2");
        await Assert.That(runs[0].Bounds.Bottom).IsEqualTo(12);
        await Assert.That(runs[^1].Bounds.Y).IsEqualTo(18);
    }

    /// <summary>Checks that the words of a right-to-left paragraph follow each other from right to left, and that the spaces ending a line hang to its left.</summary>
    [Test]
    public async Task The_words_of_a_right_to_left_line_are_placed_from_right_to_left()
    {
        using var scene = new Scene();

        scene.Column(30f).AddText(default, "\u05d0\u05d1 \u05d2\u05d3 \u05d4\u05d5", new Font("Hebrew", 10f), Color.Black);
        scene.RenderFrames();

        var glyphs = scene.Gpu.LastFrame.Glyphs.Span.ToArray();
        var places = glyphs.Where(static glyph => glyph.Id != ' ').Select(static glyph => FormattableString.Invariant($"{(int)glyph.Id:x}@{glyph.X},{glyph.Y}"));
        await Assert.That(string.Join(' ', places)).IsEqualTo("5d3@0,8 5d2@5,8 5d1@15,8 5d0@20,8 5d5@0,18 5d4@5,18");
    }

    /// <summary>Checks, with HarfBuzz and a Hebrew font every supported Windows version installs, that right-to-left lines start at the left edge and hang their spaces left of it.</summary>
    [Test]
    public async Task Right_to_left_lines_shaped_with_harf_buzz_hang_their_spaces_to_the_left()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 200));
        var column = headless.Window.AddBox(new Rect(50f, 0f, 60f, 200f), Color.White);
        column.Layout = new StackLayout();

        column.AddText(default, "\u05d0\u05d1\u05d2\u05d3\u05d4 \u05d5\u05d6\u05d7\u05d8\u05d9 \u05db\u05dc\u05de\u05e0\u05e1", new Font("Segoe UI", 16f), Color.Black);
        headless.RenderFrames();

        var lines = gpu.LastFrame.Glyphs.Span.ToArray().GroupBy(static glyph => glyph.Y).ToArray();
        await Assert.That(lines.Length).IsEqualTo(3);
        await Assert.That(lines[0].First().X).IsLessThan(50f);
        await Assert.That(lines[1].First().X).IsLessThan(50f);
        await Assert.That(lines[0].Skip(1).Min(static glyph => glyph.X)).IsEqualTo(50f);
        await Assert.That(lines[1].Skip(1).Min(static glyph => glyph.X)).IsEqualTo(50f);
        await Assert.That(lines[2].Min(static glyph => glyph.X)).IsEqualTo(50f);
    }

    /// <summary>Checks that another line breaker decides where the lines of every Text end.</summary>
    [Test]
    public async Task Another_line_breaker_breaks_the_lines_again()
    {
        using var scene = new Scene();
        scene.Column(20f).AddText(default, "ab-cd ef", _latin, Color.Black);
        scene.RenderFrames();

        scene.Window.LineBreaker = new SpacesOnly();
        scene.RenderFrames();

        await Assert.That(scene.Lines()).IsEqualTo("8:ab-c | 18:d ef");
    }

    /// <summary>Checks that a line breaker that names a place that is not after the one it was asked about is refused.</summary>
    [Test]
    public async Task A_line_breaker_that_does_not_move_forward_is_refused()
    {
        using var scene = new Scene();
        scene.Window.LineBreaker = new Stuck();
        var text = scene.Window.AddText(default, "ab", _latin, Color.Black);

        await Assert.That(() => text.Bounds).Throws<InvalidOperationException>();
        scene.Window.LineBreaker = UnicodeLineBreaker.Default;
    }

    /// <summary>Checks that a frame that changes nothing in a wrapped Text, but breaks no line anew, allocates nothing on the UI thread.</summary>
    [Test]
    public async Task Resizing_a_wrapped_text_back_and_forth_allocates_nothing_once_its_arrays_are_large_enough()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(400, 400));
        var column = headless.Window.AddBox(new Rect(0f, 0f, 200f, 300f), Color.White);
        column.Layout = new StackLayout();
        column.AddText(default, "the quick brown fox jumps over the lazy dog and keeps running until the evening comes", new Font("Segoe UI", 14f), Color.Black);
        var wide = new Rect(0f, 0f, 200f, 300f);
        var narrow = new Rect(0f, 0f, 90f, 300f);
        for (var i = 0; i < 4; i++)
        {
            column.Bounds = i % 2 == 0 ? narrow : wide;
            headless.RenderFrames();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        column.Bounds = narrow;
        headless.Platform.RunPendingFrames();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>
    /// Checks that however a Text came to its content and its width, it draws what a Text given both at once draws, over
    /// many random changes, with paragraphs of both directions, grapheme clusters and words too long to fit.
    /// </summary>
    /// <param name="seed">The seed of the changes.</param>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task A_text_changed_many_times_draws_as_one_given_its_content_at_once(int seed)
    {
        string[] pool = ["a", "bcd", "efghijklmnop", " ", " ", " ", "\n", "-", "(", ")", ",", "1", "$", "\u05d0\u05d1", "\u4e2d", "e", "\u0301", "\u200d", "\U0001F469", "\t", "\r"];
        var random = new Random(seed);
        using var changed = new Scene();
        var column = changed.Column(40f);
        var text = column.AddText(default, "", _latin, Color.Black);
        var content = "";
        var differences = new List<string>();
        for (var step = 0; step < 150; step++)
        {
            var at = random.Next(4) == 0 ? random.Next(content.Length + 1) : content.Length;
            var piece = pool[random.Next(pool.Length)];
            content = random.Next(8) == 0 ? content[..at] : content.Insert(at, piece);
            if (content.Length > 70)
                content = content[random.Next(30)..];

            var width = random.Next(6) == 0 ? 5f * random.Next(1, 20) : column.Bounds.Width;
            column.Bounds = new Rect(0f, 0f, width, 300f);
            text.Content = content;
            changed.RenderFrames();

            using var whole = new Scene();
            var expected = whole.Column(width).AddText(default, content, _latin, Color.Black);
            whole.RenderFrames();

            if (changed.Places() != whole.Places() || text.Bounds != expected.Bounds)
                differences.Add($"step {step}, width {width}: {string.Concat(content.Select(static c => c is >= ' ' and < '\u007f' ? c.ToString() : $"<{(int)c:x}>"))}");
        }

        await Assert.That(differences).IsEmpty();
    }

    /// <summary>A breaker that ends lines after spaces only.</summary>
    private sealed class SpacesOnly : ILineBreaker
    {
        /// <inheritdoc/>
        public LineBreak FindNextBreak(ReadOnlySpan<char> text, int start)
        {
            var space = text[start..].IndexOf(' ');

            return new LineBreak(space < 0 ? text.Length : start + space + 1, false);
        }
    }

    /// <summary>A breaker that never moves forward.</summary>
    private sealed class Stuck : ILineBreaker
    {
        /// <inheritdoc/>
        public LineBreak FindNextBreak(ReadOnlySpan<char> text, int start) => new(start, false);
    }

    /// <summary>Checks that a flex row shrinks a Text it has too little room for, so that the Text wraps, as CSS does.</summary>
    [Test]
    public async Task A_flex_row_shrinks_a_text_until_it_wraps_beside_what_does_not_shrink()
    {
        using var scene = new Scene();
        var row = scene.Flex(100f, 100f, LayoutAxis.Horizontal);
        var text = row.AddText(default, "aaa bbbbb ccc ddd", _latin, Color.Black);
        Element held = row.AddBox(new Rect(0f, 0f, 60f, 10f), Color.Black);
        held.SetLayoutValue(FlexLayout.Shrink, 0f);

        scene.RenderFrames();

        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 40f, 30f));
        await Assert.That(held.LayoutBounds).IsEqualTo(new Rect(40f, 0f, 60f, 10f));
    }

    /// <summary>Checks that a flex row shrinks a Text no further than its longest word, whatever the room.</summary>
    [Test]
    public async Task A_flex_row_shrinks_a_text_no_further_than_its_longest_word()
    {
        using var scene = new Scene();
        var row = scene.Flex(20f, 100f, LayoutAxis.Horizontal);

        var text = row.AddText(default, "aaa bbbbb", _latin, Color.Black);
        scene.RenderFrames();

        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 25f, 20f));
        await Assert.That(scene.Lines()).IsEqualTo("8:aaa  | 18:bbbbb");
    }

    /// <summary>Checks that new content of the same natural width but with a shorter longest word lets a flex row shrink the Text further.</summary>
    [Test]
    public async Task A_new_longest_word_is_seen_even_when_the_natural_width_stays()
    {
        using var scene = new Scene();
        var row = scene.Flex(20f, 100f, LayoutAxis.Horizontal);
        var text = row.AddText(default, "aaaaaa b", _latin, Color.Black);
        scene.RenderFrames();

        text.Content = "aaaa bbb";
        scene.RenderFrames();

        await Assert.That(text.Bounds).IsEqualTo(new Rect(0f, 0f, 20f, 20f));
    }

    /// <summary>Checks that a flex column does not shrink a wrapped Text below the height of its lines.</summary>
    [Test]
    public async Task A_flex_column_does_not_shrink_a_text_below_the_height_of_its_lines()
    {
        using var scene = new Scene();
        var column = scene.Flex(40f, 20f, LayoutAxis.Vertical);

        Element text = column.AddText(default, "aaa bbb ccc ddd eee", _latin, Color.Black);
        Element after = column.AddBox(new Rect(0f, 0f, 0f, 5f), Color.Black);
        after.SetLayoutValue(FlexLayout.Shrink, 0f);
        scene.RenderFrames();

        await Assert.That(text.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 40f, 30f));
        await Assert.That(after.LayoutBounds).IsEqualTo(new Rect(0f, 30f, 40f, 5f));
    }

    /// <summary>Checks that a flex column keeps a Text that starts from a basis of nothing as high as its lines.</summary>
    [Test]
    public async Task A_flex_column_keeps_a_text_with_a_basis_of_nothing_as_high_as_its_lines()
    {
        using var scene = new Scene();
        var column = scene.Flex(40f, 20f, LayoutAxis.Vertical);
        Element text = column.AddText(default, "aaa bbb ccc ddd eee", _latin, Color.Black);
        text.SetLayoutValue(FlexLayout.Basis, 0f);

        scene.RenderFrames();

        await Assert.That(text.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 40f, 30f));
    }

    /// <summary>A window over a recording backend and fake fonts.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The platform of the window.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>Opens a window of 200 by 400 pixels.</summary>
        public Scene()
        {
            _platform = new HeadlessPlatform { Fonts = Fonts };
            Window = new Window(_platform, Gpu, new WindowOptions("Wrapping", new PixelSize(200, 400))) { FontFallback = new FontFallbackChain(["Han"]) };
        }

        /// <summary>Gets the fake fonts.</summary>
        public FakeFontSystem Fonts { get; } = new FakeFontSystem()
            .Install("Latin", static c => c is >= 0x20 and < 0x7F or (>= 0x300 and < 0x370) or (>= 0x590 and < 0x600) or 0x200D or >= 0x1F000, 500, 800, -200)
            .Install("Han", static c => c is >= 0x4E00 and <= 0x9FFF, 1000, 800, -200)
            .Install("Hebrew", static c => c is 0x20 or (>= 0x590 and < 0x600), 500, 800, -200, isRightToLeft: true);

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Adds a Box of a width at the top-left corner of the window that stacks its children.</summary>
        /// <param name="width">The width, in physical pixels.</param>
        /// <param name="alignment">How the children are placed across it.</param>
        /// <returns>The Box.</returns>
        public Box Column(float width, LayoutAlignment alignment = LayoutAlignment.Stretch)
        {
            var column = Window.AddBox(new Rect(0f, 0f, width, 300f), Color.White);
            column.Layout = new StackLayout { Alignment = alignment };

            return column;
        }

        /// <summary>Adds a Box at the top-left corner of the window that places its children with flexbox, at their own size across it.</summary>
        /// <param name="width">The width, in physical pixels.</param>
        /// <param name="height">The height, in physical pixels.</param>
        /// <param name="axis">The axis the children follow each other along.</param>
        /// <returns>The Box.</returns>
        public Box Flex(float width, float height, LayoutAxis axis)
        {
            var box = Window.AddBox(new Rect(0f, 0f, width, height), Color.White);
            box.Layout = new FlexLayout { Axis = axis, Alignment = axis == LayoutAxis.Vertical ? LayoutAlignment.Stretch : LayoutAlignment.Start };

            return box;
        }

        /// <summary>Runs the requested frame and waits until it is presented.</summary>
        public void RenderFrames()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <summary>Describes the glyphs of the last frame as the baseline and the characters of each line, in draw order.</summary>
        /// <returns>The lines, separated by vertical bars.</returns>
        public string Lines() => string.Join(" | ", Gpu.LastFrame.Glyphs.Span.ToArray()
            .GroupBy(static glyph => glyph.Y)
            .Select(static line => FormattableString.Invariant($"{line.Key}:") + string.Concat(line.Select(static glyph => (char)glyph.Id))));

        /// <summary>Lists the pen positions of the glyphs of the last frame, line by line.</summary>
        /// <returns>The positions, with a vertical bar between lines.</returns>
        public string Pens() => string.Join(" | ", Gpu.LastFrame.Glyphs.Span.ToArray()
            .GroupBy(static glyph => glyph.Y)
            .Select(static line => string.Join(' ', line.Select(static glyph => FormattableString.Invariant($"{glyph.X}")))));

        /// <summary>Lists every glyph of the last frame with its position.</summary>
        /// <returns>The glyphs, in draw order.</returns>
        public string Places() => string.Join(' ', Gpu.LastFrame.Glyphs.Span.ToArray()
            .Select(static glyph => FormattableString.Invariant($"{(int)glyph.Id:x}@{glyph.X},{glyph.Y}")));

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();
    }
}
