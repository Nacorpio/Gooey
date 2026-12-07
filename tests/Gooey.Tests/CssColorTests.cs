using Gooey;

/// <summary>Tests that CSS color syntax is read and written exactly, and that what is not a color is refused with a message that names the problem.</summary>
public sealed class CssColorTests
{
    /// <summary>Gets the channel that an 8-bit value is read as.</summary>
    /// <param name="value">The 8-bit value.</param>
    /// <returns>The channel.</returns>
    private static float B(int value) => (float)(value / 255d); // The same arithmetic as the parser, written out so that a change of it fails a test.

    /// <summary>Checks that hex colors of 3, 4, 6 and 8 digits are read as sRGB, in any case and with spaces around them.</summary>
    /// <param name="text">The text.</param>
    /// <param name="red">The red value, from 0 to 255.</param>
    /// <param name="green">The green value, from 0 to 255.</param>
    /// <param name="blue">The blue value, from 0 to 255.</param>
    /// <param name="alpha">The alpha value, from 0 to 255.</param>
    [Test]
    [Arguments("#369", 0x33, 0x66, 0x99, 255)]
    [Arguments("#3698", 0x33, 0x66, 0x99, 0x88)]
    [Arguments("#336699", 0x33, 0x66, 0x99, 255)]
    [Arguments("#33669980", 0x33, 0x66, 0x99, 0x80)]
    [Arguments("  #ABCDEF  ", 0xAB, 0xCD, 0xEF, 255)]
    public async Task Hex_colors_are_read_as_srgb(string text, int red, int green, int blue, int alpha)
    {
        var color = CssColor.Parse(text);

        await Assert.That(color.TryGetValue(out Color srgb)).IsTrue();
        await Assert.That(srgb).IsEqualTo(new Color(B(red), B(green), B(blue), B(alpha)));
    }

    /// <summary>Checks that rgb() reads the same color in the legacy and the modern syntax, with numbers, percentages and an alpha.</summary>
    /// <param name="text">The text.</param>
    [Test]
    [Arguments("rgb(51, 102, 153)")]
    [Arguments("rgba(51, 102, 153, 1)")]
    [Arguments("rgb(51 102 153)")]
    [Arguments("RGB(51 102 153 / 100%)")]
    [Arguments("rgb(20%, 40%, 60%)")]
    [Arguments("rgb(20% 40% 60%)")]
    public async Task Rgb_reads_the_same_color_in_every_spelling(string text) =>
        await Assert.That(CssColor.ParseColor(text)).IsEqualTo(new Color(B(51), B(102), B(153)));

    /// <summary>Checks the alpha of rgb(), which is a number or a percentage and is clamped to 0 to 1.</summary>
    [Test]
    public async Task Alpha_is_a_number_or_a_percentage_and_is_clamped()
    {
        await Assert.That(CssColor.ParseColor("rgb(0 0 0 / 0.5)").A).IsEqualTo(0.5f);
        await Assert.That(CssColor.ParseColor("rgba(0, 0, 0, 25%)").A).IsEqualTo(0.25f);
        await Assert.That(CssColor.ParseColor("rgb(0 0 0 / 3)").A).IsEqualTo(1f);
        await Assert.That(CssColor.ParseColor("rgb(0 0 0 / -1)").A).IsEqualTo(0f);
    }

    /// <summary>Checks that rgb() clamps channels to the sRGB range as CSS does, and that none reads as 0.</summary>
    [Test]
    public async Task Rgb_clamps_its_channels_and_none_is_zero()
    {
        await Assert.That(CssColor.ParseColor("rgb(300 -5 255)")).IsEqualTo(new Color(1f, 0f, 1f));
        await Assert.That(CssColor.ParseColor("rgb(1e39 0 0)")).IsEqualTo(new Color(1f, 0f, 0f));
        await Assert.That(CssColor.ParseColor("rgb(none 255 none)")).IsEqualTo(new Color(0f, 1f, 0f));
    }

    /// <summary>Checks that a negative lightness is read as 0, as CSS Color 4 asks, and that a negative chroma and saturation are too.</summary>
    [Test]
    public async Task A_negative_lightness_chroma_or_saturation_is_read_as_zero()
    {
        await Assert.That(CssColor.Parse("oklab(-0.5 0.1 0.1)")).IsEqualTo(new OkLab(0f, 0.1f, 0.1f));
        await Assert.That(CssColor.Parse("oklch(-10% -0.1 20)")).IsEqualTo(new OkLch(0f, 0f, 20f));
        await Assert.That(CssColor.Parse("hsl(20 -50% 40%)")).IsEqualTo(new Hsl(20f, 0f, 0.4f));
    }

    /// <summary>Checks that hsl() is read as the Hsl case, with angle units, both syntaxes and an alpha.</summary>
    /// <param name="text">The text.</param>
    [Test]
    [Arguments("hsl(210, 50%, 40%)")]
    [Arguments("hsla(210, 50%, 40%, 1)")]
    [Arguments("hsl(210 50% 40%)")]
    [Arguments("hsl(210deg 50% 40% / 100%)")]
    [Arguments("hsl(0.58333333333333337turn 50% 40%)")]
    [Arguments("hsl(233.33333333333334grad 50 40)")]
    public async Task Hsl_is_read_as_hue_saturation_and_lightness(string text)
    {
        var color = CssColor.Parse(text);

        await Assert.That(color.TryGetValue(out Hsl hsl)).IsTrue();
        await Assert.That(MathF.Abs(hsl.H - 210f)).IsLessThan(1e-3f);
        await Assert.That(hsl.S).IsEqualTo(0.5f);
        await Assert.That(hsl.L).IsEqualTo(0.4f);
        await Assert.That(hsl.Alpha).IsEqualTo(1f);
    }

    /// <summary>Checks that oklch() and oklab() read numbers and percentages, where 100 % of a chroma is 0.4.</summary>
    [Test]
    public async Task Oklch_and_oklab_read_numbers_and_percentages()
    {
        await Assert.That(CssColor.Parse("oklch(70% 0.1 200)")).IsEqualTo(new OkLch(0.7f, 0.1f, 200f));
        await Assert.That(CssColor.Parse("oklch(0.7 25% 200deg / 50%)")).IsEqualTo(new OkLch(0.7f, 0.1f, 200f, 0.5f));
        await Assert.That(CssColor.Parse("oklab(0.5 -0.1 0.2)")).IsEqualTo(new OkLab(0.5f, -0.1f, 0.2f));
        await Assert.That(CssColor.Parse("oklch(none none none)")).IsEqualTo(new OkLch(0f, 0f, 0f));
    }

    /// <summary>Checks that color() reads Display P3 and sRGB without clamping, so that wide-gamut values survive.</summary>
    [Test]
    public async Task Color_reads_display_p3_and_srgb_without_clamping()
    {
        await Assert.That(CssColor.Parse("color(display-p3 1 0.5 0 / 0.5)")).IsEqualTo(new DisplayP3(1f, 0.5f, 0f, 0.5f));
        await Assert.That(CssColor.Parse("color(display-p3 100% 50% 0%)")).IsEqualTo(new DisplayP3(1f, 0.5f, 0f));
        await Assert.That(CssColor.Parse("color(srgb 1.2 -0.1 0.5)")).IsEqualTo(new Color(1.2f, -0.1f, 0.5f));
    }

    /// <summary>Checks that text that is not a supported color is refused, with a message that names what is wrong, and never read as a wrong color.</summary>
    /// <param name="text">The text.</param>
    /// <param name="message">A part of the message.</param>
    [Test]
    [Arguments("", "empty")]
    [Arguments("   ", "empty")]
    [Arguments("#12", "3, 4, 6 or 8 digits")]
    [Arguments("#12345", "3, 4, 6 or 8 digits")]
    [Arguments("#gg0000", "hex digit")]
    [Arguments("red", "Color names are not supported")]
    [Arguments("rgb(1 2)", "3 are expected")]
    [Arguments("rgb(1 2 3 4)", "slash")]
    [Arguments("rgb(1, 2 3)", "comma")]
    [Arguments("rgb(1 2, 3)", "spaces")]
    [Arguments("rgb(10%, 20, 30)", "all numbers or all percentages")]
    [Arguments("rgb(1, 2, none)", "all numbers or all percentages")]
    [Arguments("rgb(1 2 3", "not a supported color")]
    [Arguments("rgb(1 2 abc)", "'abc' is not a number")]
    [Arguments("rgb(1 2 3deg)", "not an angle")]
    [Arguments("rgb(1 2 3px)", "'px' is not a unit")]
    [Arguments("rgb(1 2 3 / )", "component is missing")]
    [Arguments("rgb(1 2 3 / 1 2)", "after the alpha")]
    [Arguments("rgb(1. 2 3)", "Expected a number")]
    [Arguments("hsl(10, 20, 30)", "percentages")]
    [Arguments("hsl(10%, 20%, 30%)", "percentages")]
    [Arguments("hsl(10% 20% 30%)", "not a percentage")]
    [Arguments("oklch(0.5 0.1 20%)", "not a percentage")]
    [Arguments("oklch(0.5, 0.1, 20)", "no legacy syntax")]
    [Arguments("color(rec2020 1 0 0)", "'rec2020' is not supported")]
    [Arguments("color(1 0 0)", "color space")]
    [Arguments("lab(50 0 0)", "'lab' is not supported")]
    [Arguments("rgb (1 2 3)", "no space between the function name")]
    [Arguments("rgba(1, 2, 3, none)", "no none keyword")]
    [Arguments("hsl(1e39 50% 40%)", "too large")]
    [Arguments("hsl(1e308turn 50% 40%)", "too large")]
    [Arguments("oklch(1e39 0 0)", "too large")]
    public async Task What_is_not_a_color_is_refused_with_a_message_that_names_the_problem(string text, string message)
    {
        var parsed = CssColor.TryParse(text, out var color, out var error);

        await Assert.That(parsed).IsFalse();
        await Assert.That(color.HasValue).IsFalse();
        await Assert.That(error).Contains(message);
        await Assert.That(CssColor.TryParse(text, out _)).IsFalse();
        await Assert.That(() => CssColor.Parse(text)).Throws<FormatException>().WithMessageContaining(message);
    }

    /// <summary>Checks the shortest exact string of an sRGB color: hex when every channel is an 8-bit value, and short hex when every digit repeats.</summary>
    /// <param name="red">The red value, from 0 to 255.</param>
    /// <param name="green">The green value, from 0 to 255.</param>
    /// <param name="blue">The blue value, from 0 to 255.</param>
    /// <param name="alpha">The alpha value, from 0 to 255.</param>
    /// <param name="expected">The string.</param>
    [Test]
    [Arguments(255, 255, 255, 255, "#fff")]
    [Arguments(0, 0, 0, 255, "#000")]
    [Arguments(0x33, 0x66, 0x99, 255, "#369")]
    [Arguments(0x33, 0x66, 0x9A, 255, "#33669a")]
    [Arguments(0x33, 0x66, 0x99, 0x88, "#3698")]
    [Arguments(0x33, 0x66, 0x99, 0x80, "#33669980")]
    [Arguments(0x33, 0x66, 0x99, 0, "#3690")]
    public async Task An_srgb_color_of_8_bit_channels_is_written_as_the_shortest_hex(int red, int green, int blue, int alpha, string expected) =>
        await Assert.That(CssColor.Format(new Color(B(red), B(green), B(blue), B(alpha)))).IsEqualTo(expected);

    /// <summary>Checks the strings of colors that hex cannot hold exactly.</summary>
    [Test]
    public async Task An_srgb_color_hex_cannot_hold_is_written_with_decimals_or_outside_the_gamut_as_color()
    {
        await Assert.That(CssColor.Format(new Color(0.5f, 0.25f, 1f))).IsEqualTo("rgb(127.5 63.75 255)");
        await Assert.That(CssColor.Format(new Color(0.5f, 0.25f, 1f, 0.5f))).IsEqualTo("rgb(127.5 63.75 255 / 0.5)");
        await Assert.That(CssColor.Format(new Color(1.2f, -0.1f, 0.5f))).IsEqualTo("color(srgb 1.2 -0.1 0.5)");
    }

    /// <summary>Checks that every other space is written as its own function, with an alpha only when it is not 1.</summary>
    [Test]
    public async Task Every_other_space_is_written_in_its_own_syntax()
    {
        await Assert.That(CssColor.Format(new DisplayP3(1f, 0.5f, 0f))).IsEqualTo("color(display-p3 1 0.5 0)");
        await Assert.That(CssColor.Format(new Hsl(210f, 0.5f, 0.4f, 0.5f))).IsEqualTo("hsl(210 50% 40% / 0.5)");
        await Assert.That(CssColor.Format(new OkLch(0.7f, 0.1f, 200f))).IsEqualTo("oklch(0.7 0.1 200)");
        await Assert.That(CssColor.Format(new OkLab(0.5f, -0.1f, 0.2f))).IsEqualTo("oklab(0.5 -0.1 0.2)");
    }

    /// <summary>Checks that hue, saturation and value, which CSS has no syntax for, is written as sRGB that is the same color.</summary>
    [Test]
    public async Task Hue_saturation_and_value_is_written_as_the_same_color_in_srgb()
    {
        var hsv = new Hsv(210f, 0.5f, 0.4f);

        var text = CssColor.Format(hsv);

        await Assert.That(CssColor.ParseColor(text)).IsEqualTo(hsv.ToColor());
    }

    /// <summary>Checks that a color with no value or with a channel that is not finite cannot be written.</summary>
    [Test]
    public async Task A_color_with_no_value_or_no_finite_channel_cannot_be_written()
    {
        await Assert.That(() => CssColor.Format(default(AuthoredColor))).Throws<InvalidOperationException>();
        await Assert.That(() => CssColor.Format(new Color(float.NaN, 0f, 0f))).Throws<ArgumentException>();
        await Assert.That(() => CssColor.Format(new OkLch(0.5f, float.PositiveInfinity, 0f))).Throws<ArgumentException>();
    }

    /// <summary>Checks that a buffer that is too small is reported, not overrun.</summary>
    [Test]
    public async Task A_buffer_that_is_too_small_is_reported()
    {
        Span<char> small = stackalloc char[4];

        var fits = CssColor.TryFormat(new OkLch(0.7f, 0.1f, 200f), small, out var written);

        await Assert.That(fits).IsFalse();
        await Assert.That(written).IsEqualTo(0);
    }

    /// <summary>Checks that the string of an Authored Color is CSS.</summary>
    [Test]
    public async Task The_string_of_an_authored_color_is_css()
    {
        AuthoredColor color = new OkLch(0.7f, 0.1f, 200f);

        await Assert.That(color.ToString()).IsEqualTo("oklch(0.7 0.1 200)");
        await Assert.That(default(AuthoredColor).ToString()).IsEqualTo("none");
    }

    /// <summary>Checks that reading a string written by <see cref="CssColor.Format(AuthoredColor)"/> gives back the same color in the same space, for many random colors of every space.</summary>
    [Test]
    public async Task Reading_what_was_written_gives_back_the_same_color_in_the_same_space()
    {
        var random = new Random(20261207);
        var failures = new List<string>();
        for (var i = 0; i < 3000; i++)
        {
            var alpha = i % 3 == 0 ? 1f : random.NextSingle();
            AuthoredColor[] colors =
            [
                new Color(Wide(random), Wide(random), Wide(random), alpha),
                new Color(random.NextSingle(), random.NextSingle(), random.NextSingle(), alpha),
                new Color(B(random.Next(256)), B(random.Next(256)), B(random.Next(256)), i % 2 == 0 ? 1f : B(random.Next(256))),
                new DisplayP3(Wide(random), Wide(random), Wide(random), alpha),
                new Hsl(random.NextSingle() * 360f, random.NextSingle(), random.NextSingle(), alpha),
                new OkLab(random.NextSingle(), (random.NextSingle() - 0.5f) * 0.8f, (random.NextSingle() - 0.5f) * 0.8f, alpha),
                new OkLch(random.NextSingle(), random.NextSingle() * 0.4f, random.NextSingle() * 360f, alpha),
            ];

            foreach (var color in colors)
            {
                var text = CssColor.Format(color);
                if (!CssColor.TryParse(text, out var back, out var error) || back != color)
                    failures.Add($"{color} -> {text} -> {(back.HasValue ? back.ToString() : error)}");
            }
        }

        await Assert.That(string.Join("; ", failures.Take(5))).IsEqualTo(string.Empty);
    }

    /// <summary>Checks that reading a color that is a valid string allocates nothing.</summary>
    /// <param name="text">The text.</param>
    [Test]
    [Arguments("#336699")]
    [Arguments("#3698")]
    [Arguments("rgb(51, 102, 153)")]
    [Arguments("rgb(20% 40% 60% / 50%)")]
    [Arguments("hsl(210deg 50% 40%)")]
    [Arguments("oklch(70% 0.1 200)")]
    [Arguments("oklab(0.5 -0.1 0.2)")]
    [Arguments("color(display-p3 1 0.5 0 / 0.5)")]
    [Arguments("color(srgb 1.2 -0.1 0.5)")]
    [Arguments("rgba(51, 102, 153, 0.5)")]
    [Arguments("hsla(210, 50%, 40%, 0.5)")]
    [Arguments("hsl(0.5833turn none 40% / none)")]
    [Arguments("hsl(233.3grad 50% 40%)")]
    [Arguments("hsl(3.665rad 50% 40%)")]
    [Arguments("oklch(7e-1 1.5E-1 2e2)")]
    public async Task Reading_a_color_allocates_nothing(string text)
    {
        var sink = 0f;
        for (var i = 0; i < 1000; i++)
            sink += Read(text);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100_000; i++)
            sink += Read(text);

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(sink).IsNotEqualTo(float.NaN);
    }

    /// <summary>Helper: reads a color as a span and uses it.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A number that depends on the color.</returns>
    private static float Read(string text) => CssColor.TryParse(text.AsSpan(), out var color) ? color.ToColor().R : -1f;

    /// <summary>Helper: gets a channel that may be outside 0 to 1.</summary>
    /// <param name="random">The random numbers.</param>
    /// <returns>A channel from -0.3 to 1.3.</returns>
    private static float Wide(Random random) => (random.NextSingle() * 1.6f) - 0.3f;
}
