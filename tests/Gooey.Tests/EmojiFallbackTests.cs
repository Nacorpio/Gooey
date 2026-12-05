using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests, through the recording backend and a fake font system, which font draws the clusters that are shown as emoji.</summary>
/// <remarks>
/// <para>
/// <c>Latin</c> has printable ASCII only. <c>Mono</c> draws symbols and emoji in one color, and <c>Color</c> is a color
/// emoji font. The chain lists <c>Mono</c> first, as the default chain lists Segoe UI Symbol before Segoe UI Emoji.
/// </para>
/// </remarks>
public sealed class EmojiFallbackTests
{
    /// <summary>The font of most Texts.</summary>
    private static readonly Font _latin = new("Latin", 10f);

    /// <summary>Checks that a character shown as emoji is drawn by the color font, although a font before it in the chain has it too.</summary>
    [Test]
    public async Task An_emoji_is_drawn_by_the_color_font_before_a_font_that_has_it_in_one_color()
    {
        using var scene = new Scene();

        var runs = scene.Draw("a☕😀b");

        await Assert.That(runs).IsEqualTo("Latin:a Color:☕😀 Latin:b");
    }

    /// <summary>Checks that a symbol that is text unless a variation selector asks for emoji keeps the first font of the chain that has it.</summary>
    [Test]
    public async Task A_character_shown_as_text_keeps_the_font_it_had()
    {
        using var scene = new Scene();

        var runs = scene.Draw("a❤☂b");

        await Assert.That(runs).IsEqualTo("Latin:a Mono:❤☂ Latin:b");
    }

    /// <summary>Checks that the emoji variation selector turns a text symbol into an emoji of the color font.</summary>
    [Test]
    public async Task The_emoji_variation_selector_asks_for_the_color_font()
    {
        using var scene = new Scene();

        var runs = scene.Draw("❤\uFE0F❤");

        await Assert.That(runs).IsEqualTo("Color:❤\uFE0F Mono:❤");
    }

    /// <summary>Checks that the text variation selector keeps an emoji with the first font of the chain that has it.</summary>
    [Test]
    public async Task The_text_variation_selector_keeps_an_emoji_in_the_text_font()
    {
        using var scene = new Scene();

        var runs = scene.Draw("☕\uFE0E☕");

        await Assert.That(runs).IsEqualTo("Mono:☕\uFE0E Color:☕");
    }

    /// <summary>Checks that an emoji is drawn by the color font even when the font of the Text has it, and text symbols stay with the font of the Text.</summary>
    [Test]
    public async Task An_emoji_leaves_the_font_of_the_text_for_the_color_font()
    {
        using var scene = new Scene();

        var runs = scene.Draw("❤☕❤", new Font("Mono", 10f));

        await Assert.That(runs).IsEqualTo("Mono:❤ Color:☕ Mono:❤");
    }

    /// <summary>Checks that a keycap sequence is drawn whole by the color font, although the font of the Text has its digit.</summary>
    [Test]
    public async Task A_keycap_sequence_is_drawn_whole_by_the_color_font()
    {
        using var scene = new Scene();

        var runs = scene.Draw("1 1\uFE0F\u20E3");

        await Assert.That(runs).IsEqualTo("Latin:1  Color:1\uFE0F\u20E3");
    }

    /// <summary>Checks that a flag, a skin tone, a joined family and a tag sequence each stay whole in one run of the color font.</summary>
    [Test]
    public async Task Emoji_sequences_are_never_split_across_fonts()
    {
        using var scene = new Scene();

        var runs = scene.Draw("🇸🇪☝🏽👨\u200D👩\u200D👧🏴\U000E0067\U000E007F");

        await Assert.That(runs).IsEqualTo("Color:🇸🇪☝🏽👨\u200D👩\u200D👧🏴\U000E0067\U000E007F");
    }

    /// <summary>Checks that a joined sequence of text symbols that holds an emoji is drawn by the color font.</summary>
    [Test]
    public async Task A_joined_sequence_with_an_emoji_is_drawn_by_the_color_font()
    {
        using var scene = new Scene();

        var runs = scene.Draw("🏳\u200D🌈");

        await Assert.That(runs).IsEqualTo("Color:🏳\u200D🌈");
    }

    /// <summary>Checks that a symbol with a skin tone is shown as emoji, although the symbol alone is text.</summary>
    [Test]
    public async Task A_skin_tone_asks_for_the_color_font()
    {
        using var scene = new Scene();

        var runs = scene.Draw("☝ ☝🏽", new Font("Mono", 10f));

        await Assert.That(runs).IsEqualTo("Mono:☝  Color:☝🏽");
    }

    /// <summary>Checks that a Text in a color font draws its emoji and its symbols itself.</summary>
    [Test]
    public async Task A_text_in_a_color_font_draws_its_own_emoji()
    {
        using var scene = new Scene();

        var runs = scene.Draw("❤☕", new Font("Color", 10f));

        await Assert.That(runs).IsEqualTo("Color:❤☕");
    }

    /// <summary>Checks that a chain without a color font leaves an emoji with the font of the Text.</summary>
    [Test]
    public async Task Without_a_color_font_an_emoji_stays_with_the_font_of_the_text()
    {
        using var scene = new Scene();
        scene.Window.FontFallback = new FontFallbackChain(["Mono"]);

        var runs = scene.Draw("a ☕", new Font("Mono", 10f));

        await Assert.That(runs).IsEqualTo("Mono:a ☕");
    }

    /// <summary>Checks that a sequence no font has whole goes to the color font that has its first character, before a font that has that in one color.</summary>
    [Test]
    public async Task A_sequence_no_font_has_whole_goes_to_the_color_font_with_its_first_character()
    {
        using var scene = new Scene();

        var runs = scene.Draw("👨\u200D\U0001FC00");

        await Assert.That(runs).IsEqualTo("Color:👨\u200D\U0001FC00");
    }

    /// <summary>Helper: a headless window on the recording backend with the fake fonts.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The platform of the window.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>Opens a window whose chain is <c>Mono</c>, then <c>Color</c>.</summary>
        public Scene()
        {
            var fonts = new FakeFontSystem()
                .Install("Latin", static c => c is >= 0x20 and < 0x7F, 500, 800, -200)
                .Install("Mono", static c => IsEmojiLike(c) || c is 'a' or ' ', 750, 800, -200)
                .Install("Color", static c => IsEmojiLike(c) || c is >= '0' and <= '9', 1000, 900, -300, hasColorGlyphs: true);
            _platform = new HeadlessPlatform { Fonts = fonts };
            Window = new Window(_platform, Gpu, new WindowOptions("Emoji", new PixelSize(200, 100))) { FontFallback = new FontFallbackChain(["Mono", "Color"]) };
        }

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Adds a Text, renders it, and describes the Glyph Runs as the family of each and the characters it draws.</summary>
        /// <param name="content">The content.</param>
        /// <param name="font">The font, or <see langword="null"/> for <see cref="_latin"/>.</param>
        /// <returns>The runs, in draw order, separated by spaces.</returns>
        /// <remarks>The fake fonts give one glyph for each code point, so the glyphs of the runs follow the content.</remarks>
        public string Draw(string content, Font? font = null)
        {
            Window.AddText(new Point(0f, 0f), content, font ?? _latin, Color.Black);
            _platform.RunPendingFrames();
            Window.Flush();

            var runes = content.EnumerateRunes().ToArray();

            return string.Join(' ', Gpu.LastFrame.GlyphRuns.Span.ToArray().Select(run =>
                run.Face.Family + ":" + string.Concat(runes.Skip(run.Start).Take(run.Count))));
        }

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();

        /// <summary>Helper: gets whether the symbol and emoji fonts have a code point.</summary>
        /// <param name="c">The code point.</param>
        /// <returns><see langword="true"/> for symbols, emoji and the keycap mark.</returns>
        private static bool IsEmojiLike(int c) => c is 0x20E3 or (>= 0x2300 and <= 0x2BFF) or >= 0x1F000 and < 0x1FB00 or '#' or 0xA9;
    }
}
