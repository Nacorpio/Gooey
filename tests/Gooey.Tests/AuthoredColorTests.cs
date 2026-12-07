using Gooey;

/// <summary>Tests that an Authored Color keeps the Color Space it was written in and converts to the canonical color without loss.</summary>
public sealed class AuthoredColorTests
{
    /// <summary>The color that every case below is a way of writing.</summary>
    private static readonly Color _teal = new(0.1f, 0.6f, 0.55f, 0.8f);

    /// <summary>Checks that each case reads back as itself, and as no other.</summary>
    /// <param name="space">The space the value is written in.</param>
    [Test]
    [Arguments(ColorSpace.Srgb)]
    [Arguments(ColorSpace.DisplayP3)]
    [Arguments(ColorSpace.Hsl)]
    [Arguments(ColorSpace.Hsv)]
    [Arguments(ColorSpace.OkLab)]
    [Arguments(ColorSpace.OkLch)]
    public async Task Each_case_reads_back_as_itself_and_as_no_other(ColorSpace space)
    {
        var written = Written(space);

        await Assert.That(written.HasValue).IsTrue();
        await Assert.That(written.Space).IsEqualTo(space);
        await Assert.That(Name(written)).IsEqualTo(space.ToString());
        await Assert.That(written.Value!.GetType().Name).IsEqualTo(space == ColorSpace.Srgb ? nameof(Color) : space.ToString());
    }

    /// <summary>Checks that every case converts to the same color as the conversions of <see cref="Color"/> do.</summary>
    /// <param name="space">The space the value is written in.</param>
    [Test]
    [Arguments(ColorSpace.Srgb)]
    [Arguments(ColorSpace.DisplayP3)]
    [Arguments(ColorSpace.Hsl)]
    [Arguments(ColorSpace.Hsv)]
    [Arguments(ColorSpace.OkLab)]
    [Arguments(ColorSpace.OkLch)]
    public async Task Every_case_converts_to_the_color_it_was_made_from(ColorSpace space)
    {
        var color = Written(space).ToColor();

        await Assert.That(Written(space).IsSameColorAs(_teal)).IsTrue();
        await Assert.That(MathF.Abs(color.R - _teal.R)).IsLessThan(AuthoredColor.SameColorTolerance);
        await Assert.That(color.A).IsEqualTo(_teal.A);
    }

    /// <summary>Checks that converting from any space to any space gives that space and the same color.</summary>
    [Test]
    public async Task Converting_between_any_two_spaces_keeps_the_color()
    {
        var failures = new List<string>();
        foreach (var from in Enum.GetValues<ColorSpace>())
        {
            foreach (var to in Enum.GetValues<ColorSpace>())
            {
                var converted = Written(from).ConvertTo(to);
                if (converted.Space != to || !converted.IsSameColorAs(_teal))
                    failures.Add($"{from} to {to}");
            }
        }

        await Assert.That(string.Join(", ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>Checks that converting to the space a value is already in returns it unchanged.</summary>
    [Test]
    public async Task Converting_to_the_same_space_changes_nothing()
    {
        AuthoredColor written = new Hsl(210f, 0.5f, 0.3f, 0.5f);

        await Assert.That(written.ConvertTo(ColorSpace.Hsl)).IsEqualTo(written);
    }

    /// <summary>Checks that a value outside the sRGB range survives conversion to sRGB and back.</summary>
    [Test]
    public async Task A_color_outside_the_srgb_range_is_not_clamped()
    {
        AuthoredColor vivid = new DisplayP3(1f, 0f, 0f);

        var color = vivid.ConvertTo(ColorSpace.Srgb);
        var back = color.ConvertTo(ColorSpace.DisplayP3);

        await Assert.That(color.ToColor().R).IsGreaterThan(1f);
        await Assert.That(color.ToColor().G).IsLessThan(0f);
        await Assert.That(back.IsSameColorAs(vivid)).IsTrue();
    }

    /// <summary>Checks that a default value has no case, and that it cannot be read as a color.</summary>
    [Test]
    public async Task A_default_value_has_no_case_and_cannot_be_converted()
    {
        AuthoredColor none = default;

        await Assert.That(none.HasValue).IsFalse();
        await Assert.That(none.Space).IsNull();
        await Assert.That(Name(none)).IsEqualTo("none");
        await Assert.That(() => none.ToColor()).Throws<InvalidOperationException>();
        await Assert.That(() => none.ConvertTo(ColorSpace.Hsl)).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that a space that does not exist is refused.</summary>
    [Test]
    public async Task Converting_to_a_space_that_does_not_exist_is_refused()
    {
        AuthoredColor written = _teal;

        await Assert.That(() => written.ConvertTo((ColorSpace)99)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that equality compares the space and the channels, and that <see cref="AuthoredColor.IsSameColorAs"/> compares the color.</summary>
    [Test]
    public async Task Equality_is_structural_and_the_same_color_is_a_separate_question()
    {
        AuthoredColor white = Color.White;
        AuthoredColor lightness = new Hsl(0f, 0f, 1f);

        await Assert.That(white == new AuthoredColor(Color.White)).IsTrue();
        await Assert.That(white.GetHashCode()).IsEqualTo(new AuthoredColor(Color.White).GetHashCode());
        await Assert.That(white == lightness).IsFalse();
        await Assert.That(white != lightness).IsTrue();
        await Assert.That(white.IsSameColorAs(lightness)).IsTrue();
        await Assert.That(white.IsSameColorAs(new Hsl(0f, 0f, 0.9f))).IsFalse();
    }

    /// <summary>Checks that creating a value, reading its case and comparing it allocate nothing.</summary>
    [Test]
    public async Task Creating_and_reading_values_allocates_nothing()
    {
        var sink = 0f;
        for (var i = 0; i < 1000; i++)
            sink += Touch(i);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100_000; i++)
            sink += Touch(i);

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(sink).IsNotEqualTo(float.NaN);
    }

    /// <summary>Helper: creates a value of a case chosen by the index, reads it back, and compares it.</summary>
    /// <param name="i">The index.</param>
    /// <returns>A number that depends on the work, so that it is not removed.</returns>
    private static float Touch(int i)
    {
        AuthoredColor value = (i % 3) switch
        {
            0 => new Hsl(i, 0.5f, 0.5f),
            1 => new OkLch(0.7f, 0.1f, i),
            _ => new Color(0.1f, 0.2f, 0.3f),
        };

        var sum = value.TryGetValue(out Hsl hsl) ? hsl.H : 0f;
        if (value.TryGetValue(out OkLch lch))
            sum += lch.H;

        return value == default ? -1f : sum;
    }

    /// <summary>Helper: writes <see cref="_teal"/> in a space.</summary>
    /// <param name="space">The space.</param>
    /// <returns>The value.</returns>
    private static AuthoredColor Written(ColorSpace space) => space switch
    {
        ColorSpace.Srgb => _teal,
        ColorSpace.DisplayP3 => _teal.ToDisplayP3(),
        ColorSpace.Hsl => _teal.ToHsl(),
        ColorSpace.Hsv => _teal.ToHsv(),
        ColorSpace.OkLab => _teal.ToOkLab(),
        ColorSpace.OkLch => _teal.ToOkLch(),
        _ => throw new ArgumentOutOfRangeException(nameof(space)),
    };

    /// <summary>Checks that a channel is read in the units of the case, with the opacity as the fourth.</summary>
    [Test]
    public async Task A_channel_is_read_in_the_units_of_the_case()
    {
        AuthoredColor value = new OkLch(0.7f, 0.1f, 200f, 0.5f);

        await Assert.That((value.GetChannel(0), value.GetChannel(1), value.GetChannel(2), value.GetChannel(3))).IsEqualTo((0.7f, 0.1f, 200f, 0.5f));
    }

    /// <summary>Checks that changing one channel keeps the case and every other channel exactly, with no round trip through the canonical color.</summary>
    [Test]
    public async Task Changing_one_channel_keeps_the_case_and_the_other_channels()
    {
        AuthoredColor gray = new Hsv(210f, 0f, 0.5f, 0.8f);

        var changed = gray.WithChannel(2, 0.25f);

        await Assert.That(changed).IsEqualTo(new AuthoredColor(new Hsv(210f, 0f, 0.25f, 0.8f)));
    }

    /// <summary>Checks that a channel outside 0 to 3 and a value with no case are refused.</summary>
    [Test]
    public async Task A_missing_channel_or_a_missing_case_is_refused()
    {
        AuthoredColor value = new Hsv(210f, 0.5f, 0.5f);

        await Assert.That(() => value.GetChannel(4)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => value.WithChannel(-1, 0f)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => default(AuthoredColor).GetChannel(0)).Throws<InvalidOperationException>();
        await Assert.That(() => default(AuthoredColor).WithChannel(0, 0f)).Throws<InvalidOperationException>();
    }

    /// <summary>Helper: names the case of a value with a <see langword="switch"/> that the compiler checks for exhaustiveness.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The name of the space.</returns>
    private static string Name(AuthoredColor value) => value switch
    {
        Color => "Srgb",
        DisplayP3 => "DisplayP3",
        Hsl => "Hsl",
        Hsv => "Hsv",
        OkLab => "OkLab",
        OkLch => "OkLch",
        null => "none",
    };
}
