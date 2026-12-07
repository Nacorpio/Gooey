using Gooey;

/// <summary>Tests that a Color converts to and from linear sRGB, Display P3, HSL, HSV, OKLab and OKLCH, and that values outside the sRGB range survive.</summary>
public sealed class ColorConversionTests
{
    /// <summary>The largest difference between a converted channel and its published reference value.</summary>
    private const float ReferenceTolerance = 5e-4f;

    /// <summary>The largest difference between a channel and itself after a round trip.</summary>
    private const float RoundTripTolerance = 2e-4f;

    /// <summary>Colors inside and far outside the sRGB range, with an alpha below one, for the round trips.</summary>
    private static readonly Color[] _samples =
    [
        new(0.2f, 0.4f, 0.6f, 0.3f),
        new(0.9f, 0.1f, 0.4f),
        new(0f, 0f, 0f),
        new(1f, 1f, 1f),
        new(0.5f, 0.5f, 0.5f, 0.75f),
        new(1.2f, -0.1f, 0.5f),
        new(-0.2f, 0.5f, 1.3f, 0.6f),
        new(0.3f, 1.7f, -0.4f),
        new(2f, 0.5f, 0.25f),
        new(-0.3f, -0.2f, 0.8f),
    ];

    /// <summary>Checks one channel against a reference value.</summary>
    /// <param name="actual">The converted channel.</param>
    /// <param name="expected">The published value.</param>
    /// <param name="tolerance">The largest allowed difference.</param>
    private static async Task Near(float actual, float expected, float tolerance = ReferenceTolerance)
        => await Assert.That(MathF.Abs(actual - expected) <= tolerance).IsTrue().Because($"expected {expected} but got {actual}");

    /// <summary>Checks that two colors have the same channels, up to a tolerance.</summary>
    /// <param name="actual">The color after the round trip.</param>
    /// <param name="expected">The original color.</param>
    private static async Task SameColor(Color actual, Color expected)
    {
        await Near(actual.R, expected.R, RoundTripTolerance);
        await Near(actual.G, expected.G, RoundTripTolerance);
        await Near(actual.B, expected.B, RoundTripTolerance);
        await Near(actual.A, expected.A, 0f);
    }

    /// <summary>Checks that the sRGB transfer function matches the published values of CSS Color 4.</summary>
    [Test]
    public async Task Converting_to_linear_srgb_removes_the_gamma_encoding()
    {
        var linear = new Color(0.5f, 0.04045f, 1f, 0.25f).ToLinearSrgb();

        await Near(linear.R, 0.21404114f);
        await Near(linear.G, 0.04045f / 12.92f);
        await Near(linear.B, 1f);
        await Near(linear.Alpha, 0.25f, 0f);
    }

    /// <summary>Checks that srgb red is the published Display P3 color.</summary>
    [Test]
    public async Task Srgb_red_converts_to_the_published_display_p3_values()
    {
        var p3 = new Color(1f, 0f, 0f).ToDisplayP3();

        await Near(p3.R, 0.9175f);
        await Near(p3.G, 0.2003f);
        await Near(p3.B, 0.1386f);
    }

    /// <summary>Checks that srgb green is the published Display P3 color.</summary>
    [Test]
    public async Task Srgb_green_converts_to_the_published_display_p3_values()
    {
        var p3 = new Color(0f, 1f, 0f).ToDisplayP3();

        await Near(p3.R, 0.4584f);
        await Near(p3.G, 0.9853f);
        await Near(p3.B, 0.2983f);
    }

    /// <summary>Checks that the Display P3 primary lies outside sRGB and is not clipped.</summary>
    [Test]
    public async Task Display_p3_red_converts_to_srgb_channels_outside_the_unit_range()
    {
        var color = new DisplayP3(1f, 0f, 0f).ToColor();

        await Near(color.R, 1.0931f);
        await Near(color.G, -0.2267f);
        await Near(color.B, -0.1501f);
    }

    /// <summary>Checks that a color converts to the published HSL values of CSS Color 4.</summary>
    [Test]
    public async Task Converting_to_hsl_gives_the_css_hue_saturation_and_lightness()
    {
        var hsl = new Color(0.2f, 0.4f, 0.6f, 0.5f).ToHsl();

        await Near(hsl.H, 210f, 1e-3f);
        await Near(hsl.S, 0.5f);
        await Near(hsl.L, 0.4f);
        await Near(hsl.Alpha, 0.5f, 0f);
    }

    /// <summary>Checks that HSL reads the hue around the whole circle.</summary>
    [Test]
    public async Task Hsl_hues_wrap_around_the_circle()
    {
        await SameColor(new Hsl(-120f, 1f, 0.5f).ToColor(), new Color(0f, 0f, 1f));
        await SameColor(new Hsl(480f, 1f, 0.5f).ToColor(), new Color(0f, 1f, 0f));
    }

    /// <summary>Checks that a color converts to the HSV values from its definition.</summary>
    [Test]
    public async Task Converting_to_hsv_gives_the_hue_saturation_and_value()
    {
        var hsv = new Color(0.8f, 0.8f, 0.4f).ToHsv();

        await Near(hsv.H, 60f, 1e-3f);
        await Near(hsv.S, 0.5f);
        await Near(hsv.V, 0.8f);
        await SameColor(new Hsv(120f, 1f, 1f).ToColor(), new Color(0f, 1f, 0f));
    }

    /// <summary>Checks that the sRGB primaries convert to the OKLab reference values of Björn Ottosson.</summary>
    [Test]
    public async Task Srgb_primaries_convert_to_the_oklab_reference_values()
    {
        var red = new Color(1f, 0f, 0f).ToOkLab();
        var green = new Color(0f, 1f, 0f).ToOkLab();
        var blue = new Color(0f, 0f, 1f).ToOkLab();

        await Near(red.L, 0.62796f);
        await Near(red.A, 0.22486f);
        await Near(red.B, 0.12585f);
        await Near(green.L, 0.86644f);
        await Near(green.A, -0.23389f);
        await Near(green.B, 0.17943f);
        await Near(blue.L, 0.45201f);
        await Near(blue.A, -0.03246f);
        await Near(blue.B, -0.31153f);
    }

    /// <summary>Checks that white and black have no chroma and the lightness limits.</summary>
    [Test]
    public async Task White_and_black_convert_to_oklab_with_no_chroma()
    {
        var white = Color.White.ToOkLab();
        var black = Color.Black.ToOkLab();

        await Near(white.L, 1f);
        await Near(white.A, 0f);
        await Near(white.B, 0f);
        await Near(black.L, 0f);
    }

    /// <summary>Checks that sRGB red is the published OKLCH color of CSS Color 4.</summary>
    [Test]
    public async Task Srgb_red_converts_to_the_published_oklch_values()
    {
        var red = new Color(1f, 0f, 0f).ToOkLch();

        await Near(red.L, 0.62796f);
        await Near(red.C, 0.25768f);
        await Near(red.H, 29.234f, 5e-2f);
    }

    /// <summary>Checks that a gray has the hue zero.</summary>
    [Test]
    public async Task A_gray_has_a_hue_of_zero()
    {
        var gray = new Color(0.5f, 0.5f, 0.5f).ToOkLch();

        await Near(gray.H, 0f, 0f);
        await Near(gray.C, 0f, 1e-4f);
    }

    /// <summary>Checks that an OKLCH color beyond sRGB converts without clipping.</summary>
    [Test]
    public async Task An_oklch_color_beyond_srgb_converts_to_channels_outside_the_unit_range()
    {
        var color = new OkLch(0.7f, 0.35f, 150f).ToColor();

        await Assert.That(color.R < 0f).IsTrue();
        await Assert.That(color.G > 1f || color.B > 1f || color.B < 0f).IsTrue();
    }

    /// <summary>Checks that every Color Space returns the original color, including colors outside the sRGB range.</summary>
    [Test]
    public async Task Round_trips_through_every_color_space_return_the_original_color()
    {
        foreach (var color in _samples)
        {
            await SameColor(color.ToLinearSrgb().ToColor(), color);
            await SameColor(color.ToDisplayP3().ToColor(), color);
            await SameColor(color.ToOkLab().ToColor(), color);
            await SameColor(color.ToOkLch().ToColor(), color);

            if (color.R is >= 0f and <= 1f && color.G is >= 0f and <= 1f && color.B is >= 0f and <= 1f)
            {
                await SameColor(color.ToHsl().ToColor(), color);
                await SameColor(color.ToHsv().ToColor(), color);
            }
        }
    }

    /// <summary>Checks that HSL and HSV keep colors outside the sRGB range.</summary>
    [Test]
    public async Task Hsl_and_hsv_keep_colors_outside_the_srgb_range()
    {
        foreach (var color in _samples)
        {
            await SameColor(color.ToHsl().ToColor(), color);
            await SameColor(color.ToHsv().ToColor(), color);
        }
    }

    /// <summary>Checks that converting through a chain of Color Spaces keeps a wide-gamut color.</summary>
    [Test]
    public async Task A_chain_of_conversions_keeps_a_wide_gamut_color()
    {
        var original = new Color(1.2f, -0.1f, 0.5f, 0.4f);

        var result = original.ToDisplayP3().ToColor().ToOkLch().ToColor().ToHsl().ToColor().ToHsv().ToColor().ToLinearSrgb().ToColor().ToOkLab().ToColor();

        await SameColor(result, original);
    }
}
