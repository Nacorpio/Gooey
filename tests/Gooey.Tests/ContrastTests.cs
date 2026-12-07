using Gooey;

/// <summary>Tests the WCAG 2.2 contrast ratio and the APCA Lc value against published values.</summary>
public sealed class ContrastTests
{
    /// <summary>Gets a gray or color from three hex digits or six, as a text color or background would be written.</summary>
    /// <param name="hex">The hex color.</param>
    /// <returns>The color.</returns>
    private static Color C(string hex) => CssColor.ParseColor(hex);

    /// <summary>Checks the WCAG ratio of colors whose ratios are published: black on white is 21:1, and the ratios that contrast checkers give for grays on white.</summary>
    /// <param name="text">The text color.</param>
    /// <param name="background">The background color.</param>
    /// <param name="expected">The published ratio, rounded to two decimals.</param>
    [Test]
    [Arguments("#000", "#fff", 21.00)]
    [Arguments("#fff", "#fff", 1.00)]
    [Arguments("#767676", "#fff", 4.54)]
    [Arguments("#777", "#fff", 4.48)]
    [Arguments("#595959", "#fff", 7.00)]
    [Arguments("#949494", "#fff", 3.03)]
    public async Task The_wcag_ratio_matches_published_values(string text, string background, double expected)
    {
        var ratio = Contrast.Wcag(C(text), C(background)).Ratio;

        await Assert.That(Math.Round(ratio, 2)).IsEqualTo(expected);
    }

    /// <summary>Checks that the ratio is the same when the two colors swap places.</summary>
    [Test]
    public async Task The_wcag_ratio_is_the_same_when_the_colors_swap_places()
    {
        var one = Contrast.Wcag(C("#336699"), C("#ffeedd"));
        var other = Contrast.Wcag(C("#ffeedd"), C("#336699"));

        await Assert.That(one.Ratio).IsEqualTo(other.Ratio);
    }

    /// <summary>Checks each level at its threshold: a ratio at the threshold passes, and one just under fails, without rounding.</summary>
    [Test]
    public async Task Each_level_passes_at_its_threshold_and_fails_just_under_it()
    {
        await Assert.That(new WcagContrast(4.5).PassesAaForNormalText).IsTrue();
        await Assert.That(new WcagContrast(4.4999).PassesAaForNormalText).IsFalse();
        await Assert.That(new WcagContrast(3d).PassesAaForLargeText).IsTrue();
        await Assert.That(new WcagContrast(2.9999).PassesAaForLargeText).IsFalse();
        await Assert.That(new WcagContrast(7d).PassesAaaForNormalText).IsTrue();
        await Assert.That(new WcagContrast(6.9999).PassesAaaForNormalText).IsFalse();
        await Assert.That(new WcagContrast(4.5).PassesAaaForLargeText).IsTrue();
        await Assert.That(new WcagContrast(4.4999).PassesAaaForLargeText).IsFalse();
    }

    /// <summary>Checks the levels of real colors: a gray that passes AA only for large text, and the first gray that passes AA for normal text.</summary>
    [Test]
    public async Task The_levels_of_real_colors_follow_their_ratios()
    {
        var fails = Contrast.Wcag(C("#949494"), Color.White);
        var passesAa = Contrast.Wcag(C("#767676"), Color.White);
        var passesAaa = Contrast.Wcag(C("#595959"), Color.White);

        await Assert.That((fails.PassesAaForLargeText, fails.PassesAaForNormalText, fails.PassesAaaForLargeText)).IsEqualTo((true, false, false));
        await Assert.That((passesAa.PassesAaForNormalText, passesAa.PassesAaaForNormalText, passesAa.PassesAaaForLargeText)).IsEqualTo((true, false, true));
        await Assert.That((passesAaa.PassesAaForNormalText, passesAaa.PassesAaaForNormalText)).IsEqualTo((true, true));
    }

    /// <summary>Checks that a text color that is not opaque is composited over the background first, in gamma-encoded sRGB.</summary>
    [Test]
    public async Task A_translucent_text_color_is_composited_over_the_background_first()
    {
        var translucent = new Color(0f, 0f, 0f, 0.5f);
        var flat = new Color(0.5f, 0.5f, 0.5f);

        await Assert.That(Contrast.Wcag(translucent, Color.White).Ratio).IsEqualTo(Contrast.Wcag(flat, Color.White).Ratio);
        await Assert.That(Contrast.Apca(translucent, Color.White)).IsEqualTo(Contrast.Apca(flat, Color.White));
        await Assert.That(Contrast.Wcag(new Color(0f, 0f, 0f, 0f), Color.White).Ratio).IsEqualTo(1d);
    }

    /// <summary>Checks that the alpha of the background is ignored, because the background is treated as opaque.</summary>
    [Test]
    public async Task The_alpha_of_the_background_is_ignored()
    {
        var text = C("#336699");

        await Assert.That(Contrast.Wcag(text, new Color(1f, 1f, 1f, 0.2f)).Ratio).IsEqualTo(Contrast.Wcag(text, Color.White).Ratio);
    }

    /// <summary>Checks that channels outside the sRGB range are clipped, as they display.</summary>
    [Test]
    public async Task Channels_outside_the_srgb_range_are_clipped_as_they_display()
    {
        var brighter = new Color(1.5f, 1.2f, 3f);

        await Assert.That(Contrast.Wcag(Color.Black, brighter).Ratio).IsEqualTo(21d);
        await Assert.That(Contrast.Apca(Color.Black, brighter)).IsEqualTo(Contrast.Apca(Color.Black, Color.White));
        await Assert.That(Contrast.RelativeLuminance(new Color(-1f, -1f, -1f))).IsEqualTo(0d);
    }

    /// <summary>Checks the relative luminance of the extremes and of the primaries by their WCAG weights.</summary>
    [Test]
    public async Task The_relative_luminance_of_the_extremes_and_primaries_follows_the_wcag_weights()
    {
        await Assert.That(Contrast.RelativeLuminance(Color.White)).IsEqualTo(1d);
        await Assert.That(Contrast.RelativeLuminance(Color.Black)).IsEqualTo(0d);
        await Assert.That(Contrast.RelativeLuminance(new Color(1f, 0f, 0f))).IsEqualTo(0.2126);
        await Assert.That(Contrast.RelativeLuminance(new Color(0f, 1f, 0f))).IsEqualTo(0.7152);
        await Assert.That(Contrast.RelativeLuminance(new Color(0f, 0f, 1f))).IsEqualTo(0.0722);
    }

    /// <summary>Checks the APCA Lc of the pairs that its published test table (APCA-W3 0.0.98G-4g) lists: positive for dark text on light, negative for light on dark.</summary>
    /// <param name="text">The text color.</param>
    /// <param name="background">The background color.</param>
    /// <param name="expected">The published Lc, rounded to two decimals.</param>
    [Test]
    [Arguments("#000", "#fff", 106.04)]
    [Arguments("#fff", "#000", -107.88)]
    [Arguments("#888", "#fff", 63.06)]
    [Arguments("#fff", "#888", -68.54)]
    [Arguments("#000", "#aaa", 58.15)]
    [Arguments("#aaa", "#000", -56.24)]
    [Arguments("#123", "#def", 91.67)]
    public async Task The_apca_value_matches_the_published_test_pairs(string text, string background, double expected)
    {
        var lc = Contrast.Apca(C(text), C(background));

        await Assert.That(Math.Round(lc, 2)).IsEqualTo(expected);
    }

    /// <summary>Checks that colors too close in lightness give an Lc of 0, and that an Lc under the clip of 10 is 0 as well.</summary>
    [Test]
    public async Task Colors_too_close_in_lightness_give_an_apca_value_of_zero()
    {
        await Assert.That(Contrast.Apca(C("#888"), C("#888"))).IsEqualTo(0d);
        await Assert.That(Contrast.Apca(C("#888"), C("#898989"))).IsEqualTo(0d);
        await Assert.That(Contrast.Apca(C("#fff"), C("#fefefe"))).IsEqualTo(0d);
    }

    /// <summary>Checks that a NaN channel or alpha reads as 0, so that neither contrast is NaN.</summary>
    [Test]
    public async Task A_nan_channel_reads_as_zero()
    {
        var broken = new Color(float.NaN, float.NaN, float.NaN, float.NaN);

        var wcag = Contrast.Wcag(broken, Color.White).Ratio;
        var apca = Contrast.Apca(broken, Color.White);

        await Assert.That(double.IsNaN(wcag)).IsFalse();
        await Assert.That(double.IsNaN(apca)).IsFalse();
    }

    /// <summary>Checks that computing either contrast allocates nothing.</summary>
    [Test]
    public async Task Computing_contrast_allocates_nothing()
    {
        var text = new Color(0.2f, 0.4f, 0.6f, 0.9f);
        var sink = 0d;
        for (var i = 0; i < 1000; i++)
            sink += Measure(text);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100_000; i++)
            sink += Measure(text);

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(sink).IsNotEqualTo(double.NaN);
    }

    /// <summary>Helper: computes both contrasts of a text color on white.</summary>
    /// <param name="text">The text color.</param>
    /// <returns>A number that depends on both, so that neither is removed.</returns>
    private static double Measure(Color text) => Contrast.Wcag(text, Color.White).Ratio + Contrast.Apca(text, Color.White);
}
