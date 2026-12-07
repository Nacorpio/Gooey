using Gooey;

/// <summary>Tests that a Theme holds Token values, inherits the rest from its base Theme, and refuses a value of the wrong type.</summary>
public sealed class ThemeTests
{
    /// <summary>The accent of the tests.</summary>
    private static readonly Color _green = new(0f, 1f, 0f);

    /// <summary>A second color of the tests.</summary>
    private static readonly Color _blue = new(0f, 0f, 1f);

    /// <summary>Checks that a Theme without overrides gives the default of every Token.</summary>
    [Test]
    public async Task A_theme_without_overrides_gives_the_default_of_every_token()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var radius = registry.Declare("radius.md", 6f, "The radius.");

        var theme = Theme.Create(registry);

        await Assert.That(theme.Get(accent)).IsEqualTo(Color.Black);
        await Assert.That(theme.Get(radius)).IsEqualTo(6f);
        await Assert.That(theme.Base).IsNull();
    }

    /// <summary>Checks that an override replaces one Token and leaves the others at their defaults.</summary>
    [Test]
    public async Task An_override_replaces_one_token_and_leaves_the_others()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var radius = registry.Declare("radius.md", 6f, "The radius.");

        var theme = Theme.Create(registry).With(accent, _green);

        await Assert.That(theme.Get(accent)).IsEqualTo(_green);
        await Assert.That(theme.Get(radius)).IsEqualTo(6f);
    }

    /// <summary>Checks that With makes a new Theme and leaves the first one as it was.</summary>
    [Test]
    public async Task Overriding_makes_a_new_theme_and_leaves_the_first_as_it_was()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var first = Theme.Create(registry);

        var second = first.With(accent, _green);

        await Assert.That(first.Get(accent)).IsEqualTo(Color.Black);
        await Assert.That(second.Get(accent)).IsEqualTo(_green);
    }

    /// <summary>Checks that a derived Theme takes what it does not override from its base Theme, and names it.</summary>
    [Test]
    public async Task A_derived_theme_takes_what_it_does_not_override_from_its_base()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var surface = registry.Declare("color.surface", Color.White, "The surface.");
        var baseTheme = Theme.Create(registry).With(accent, _green).With(surface, _blue);

        var derived = baseTheme.Derive().With(accent, Color.Black);

        await Assert.That(derived.Get(accent)).IsEqualTo(Color.Black);
        await Assert.That(derived.Get(surface)).IsEqualTo(_blue);
        await Assert.That(derived.Base).IsSameReferenceAs(baseTheme);
    }

    /// <summary>Checks that a Token declared after a Theme was made gives its default, without failing.</summary>
    [Test]
    public async Task A_token_declared_after_the_theme_was_made_gives_its_default()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var theme = Theme.Create(registry).With(accent, _green).Derive();

        var later = registry.Declare("radius.lg", 12f, "The large radius.");

        await Assert.That(theme.Get(later)).IsEqualTo(12f);
        await Assert.That(theme.Get(accent)).IsEqualTo(_green);
    }

    /// <summary>Checks that a value of the wrong type is refused with a message that names the Token and both types.</summary>
    [Test]
    public async Task A_value_of_the_wrong_type_is_refused_and_names_the_token_and_both_types()
    {
        var registry = new TokenRegistry();
        var radius = registry.Declare("radius.md", 6f, "The radius.");
        var theme = Theme.Create(registry);

        var error = await Assert.That(() => theme.With((IToken)radius, "round")).Throws<ArgumentException>();

        await Assert.That(error!.Message).Contains("radius.md");
        await Assert.That(error.Message).Contains("Single");
        await Assert.That(error.Message).Contains("String");
    }

    /// <summary>Checks that a Token of another registry is refused, with its name.</summary>
    [Test]
    public async Task A_token_of_another_registry_is_refused_and_named()
    {
        var theme = Theme.Create(new TokenRegistry());
        var stranger = new TokenRegistry().Declare("color.accent", Color.Black, "The accent.");

        var set = await Assert.That(() => theme.With(stranger, _green)).Throws<ArgumentException>();
        var read = await Assert.That(() => theme.Get(stranger)).Throws<ArgumentException>();

        await Assert.That(set!.Message).Contains("color.accent");
        await Assert.That(read!.Message).Contains("color.accent");
    }

    /// <summary>Checks that reading a Token from a Theme allocates nothing, whatever it holds.</summary>
    [Test]
    public async Task Reading_a_token_from_a_theme_allocates_nothing()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var radius = registry.Declare("radius.md", 6f, "The radius.");
        var theme = Theme.Create(registry).With(accent, _green).Derive();
        Read(theme, accent, radius, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = Read(theme, accent, radius, 10_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(sum).IsEqualTo(70_000f);
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Helper: reads a color and a number from a Theme over and over.</summary>
    /// <param name="theme">The Theme.</param>
    /// <param name="accent">The color Token, which holds green.</param>
    /// <param name="radius">The number Token, which holds 6.</param>
    /// <param name="times">The number of rounds.</param>
    /// <returns>The sum of the green channel and the number of every round.</returns>
    private static float Read(Theme theme, Token<Color> accent, Token<float> radius, int times)
    {
        var sum = 0f;
        for (var i = 0; i < times; i++)
            sum += theme.Get(accent).G + theme.Get(radius);

        return sum;
    }
}
