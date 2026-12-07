using Gooey;

/// <summary>Tests that a Theme keeps Token values for each Theme Variant, and which value a Variant reads when it sets none.</summary>
public sealed class ThemeVariantTests
{
    /// <summary>The color a Theme sets for light.</summary>
    private static readonly Color _light = new(1f, 1f, 1f);

    /// <summary>The color a Theme sets for dark.</summary>
    private static readonly Color _dark = new(0.1f, 0.1f, 0.1f);

    /// <summary>The color a Theme sets for high contrast.</summary>
    private static readonly Color _contrast = new(0f, 0f, 0f);

    /// <summary>The color of a Token that no Variant sets.</summary>
    private static readonly Color _plain = new(0.5f, 0.5f, 0.5f);

    /// <summary>Checks that each Variant reads its own value of a Token.</summary>
    [Test]
    public async Task Each_variant_reads_its_own_value_of_a_token()
    {
        var registry = new TokenRegistry();
        var surface = registry.Declare("color.surface", _plain, "The surface.");

        var theme = Theme.Create(registry)
            .With(ThemeVariant.Light, surface, _light)
            .With(ThemeVariant.Dark, surface, _dark)
            .With(ThemeVariant.HighContrast, surface, _contrast);

        await Assert.That(theme.Get(surface, ThemeVariant.Light)).IsEqualTo(_light);
        await Assert.That(theme.Get(surface, ThemeVariant.Dark)).IsEqualTo(_dark);
        await Assert.That(theme.Get(surface, ThemeVariant.HighContrast)).IsEqualTo(_contrast);
        await Assert.That(theme.Get(surface)).IsEqualTo(_plain);
    }

    /// <summary>Checks that a Token a Variant leaves out takes the value the Theme sets for every Variant, and else its default.</summary>
    [Test]
    public async Task A_token_a_variant_leaves_out_takes_the_value_set_for_every_variant()
    {
        var registry = new TokenRegistry();
        var surface = registry.Declare("color.surface", _plain, "The surface.");
        var border = registry.Declare("color.border", _plain, "The border.");
        var radius = registry.Declare("radius.md", 6f, "The radius.");

        var theme = Theme.Create(registry)
            .With(border, _contrast)
            .With(ThemeVariant.Dark, surface, _dark);

        await Assert.That(theme.Get(border, ThemeVariant.Dark)).IsEqualTo(_contrast);
        await Assert.That(theme.Get(radius, ThemeVariant.Dark)).IsEqualTo(6f);
        await Assert.That(theme.Get(surface, ThemeVariant.Light)).IsEqualTo(_plain);
    }

    /// <summary>Checks that a Variant the Theme does not define takes the Variant of its base Theme.</summary>
    [Test]
    public async Task A_variant_the_theme_does_not_define_takes_the_variant_of_its_base_theme()
    {
        var registry = new TokenRegistry();
        var surface = registry.Declare("color.surface", _plain, "The surface.");
        var accent = registry.Declare("color.accent", _plain, "The accent.");
        var baseTheme = Theme.Create(registry).With(ThemeVariant.Dark, surface, _dark);

        var derived = baseTheme.Derive().With(accent, _contrast);

        await Assert.That(derived.Get(surface, ThemeVariant.Dark)).IsEqualTo(_dark);
        await Assert.That(derived.Get(accent, ThemeVariant.Dark)).IsEqualTo(_contrast);
        await Assert.That(derived.Get(surface, ThemeVariant.Light)).IsEqualTo(_plain);
    }

    /// <summary>Checks that the Variant a derived Theme sets wins over the base, and the value it sets for every Variant wins over the base's Variant.</summary>
    [Test]
    public async Task What_a_derived_theme_sets_wins_over_its_base_in_every_variant()
    {
        var registry = new TokenRegistry();
        var surface = registry.Declare("color.surface", _plain, "The surface.");
        var accent = registry.Declare("color.accent", _plain, "The accent.");
        var baseTheme = Theme.Create(registry)
            .With(ThemeVariant.Dark, surface, _dark)
            .With(ThemeVariant.Dark, accent, _dark);

        var derived = baseTheme.Derive()
            .With(ThemeVariant.Dark, surface, _light)
            .With(accent, _contrast);

        await Assert.That(derived.Get(surface, ThemeVariant.Dark)).IsEqualTo(_light);
        await Assert.That(derived.Get(accent, ThemeVariant.Dark)).IsEqualTo(_contrast);
        await Assert.That(baseTheme.Get(accent, ThemeVariant.Dark)).IsEqualTo(_dark);
    }

    /// <summary>Checks that Variants are compared by name, that the built-in ones differ, and that a Variant can be made from a name.</summary>
    [Test]
    public async Task Variants_are_compared_by_name()
    {
        await Assert.That(new ThemeVariant("dark")).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(ThemeVariant.Dark).IsNotEqualTo(ThemeVariant.Light);
        await Assert.That(ThemeVariant.HighContrast.Name).IsEqualTo("high-contrast");
        await Assert.That(default(ThemeVariant)).IsEqualTo(ThemeVariant.Light);
        await Assert.That(() => new ThemeVariant("")).Throws<ArgumentException>();
    }

    /// <summary>Checks that a wrong-typed value is refused for a Variant too, naming the Token.</summary>
    [Test]
    public async Task A_value_of_the_wrong_type_is_refused_for_a_variant_too()
    {
        var registry = new TokenRegistry();
        var radius = registry.Declare("radius.md", 6f, "The radius.");
        var theme = Theme.Create(registry);

        var error = await Assert.That(() => theme.With(ThemeVariant.Dark, (IToken)radius, "round")).Throws<ArgumentException>();

        await Assert.That(error!.Message).Contains("radius.md");
    }

    /// <summary>Checks that reading a Token for a Variant allocates nothing.</summary>
    [Test]
    public async Task Reading_a_token_for_a_variant_allocates_nothing()
    {
        var registry = new TokenRegistry();
        var radius = registry.Declare("radius.md", 6f, "The radius.");
        var theme = Theme.Create(registry).With(ThemeVariant.Dark, radius, 4f).Derive();
        Read(theme, radius, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = Read(theme, radius, 10_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(sum).IsEqualTo(100_000f);
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Helper: reads a number from the dark and the light Variant over and over.</summary>
    /// <param name="theme">The Theme.</param>
    /// <param name="radius">The number Token, which is 4 in dark and 6 otherwise.</param>
    /// <param name="times">The number of rounds.</param>
    /// <returns>The sum of every round.</returns>
    private static float Read(Theme theme, Token<float> radius, int times)
    {
        var sum = 0f;
        for (var i = 0; i < times; i++)
            sum += theme.Get(radius, ThemeVariant.Dark) + theme.Get(radius, ThemeVariant.Light);

        return sum;
    }
}
