using Gooey;

/// <summary>Tests that apps, Extensions and Themes register Densities of their own, that every Theme resolves them through their base and scale, and that invalid ones are reported by name and fall back.</summary>
public sealed class DensityRegistryTests
{
    /// <summary>Checks that a registered Density is listed next to the built-in ones, with its display name.</summary>
    [Test]
    public async Task A_registered_density_is_listed_next_to_the_built_in_ones()
    {
        var tokens = new Tokens();

        var registration = tokens.Registry.Densities.Register(new DensityDefinition("ultra-compact", "Ultra compact") { BasedOn = Density.Compact, Scale = 0.6f });

        await Assert.That(registration.IsValid).IsTrue();
        await Assert.That(registration.Messages).IsEmpty();
        await Assert.That(registration.Density).IsEqualTo(new Density("ultra-compact"));
        await Assert.That(tokens.Registry.Densities.All.SequenceEqual([Density.Compact, Density.Normal, Density.Roomy, registration.Density])).IsTrue();
        await Assert.That(tokens.Registry.Densities.GetDisplayName(registration.Density)).IsEqualTo("Ultra compact");
        await Assert.That(tokens.Registry.Densities.GetDisplayName(Density.Roomy)).IsEqualTo("Roomy");
        await Assert.That(tokens.Registry.Densities.Contains(new Density("presentation"))).IsFalse();
    }

    /// <summary>Checks that a Theme that was made before a Density was registered resolves it through the base and the scale.</summary>
    [Test]
    public async Task A_theme_made_before_the_density_resolves_it_through_the_base_and_the_scale()
    {
        var tokens = new Tokens();
        var older = tokens.Theme.With(tokens.Gap, 10f);
        var ultra = tokens.Registry.Densities.Register(new DensityDefinition("ultra-compact", "Ultra compact") { BasedOn = Density.Compact, Scale = 0.5f }).Density;

        await Assert.That(older.Get(tokens.Gap, ThemeVariant.Light, ultra)).IsEqualTo(3.75f);
        await Assert.That(older.GetDensityScale(ultra)).IsEqualTo(0.375f);
        await Assert.That(older.Derive().Get(tokens.Gap, ThemeVariant.Light, ultra)).IsEqualTo(3.75f);
    }

    /// <summary>Checks that a Density resolves through a chain of bases, and that a Theme that retunes a base changes every Density built on it.</summary>
    [Test]
    public async Task A_density_resolves_through_a_chain_of_bases()
    {
        var tokens = new Tokens();
        var densities = tokens.Registry.Densities;
        var presentation = densities.Register(new DensityDefinition("presentation", "Presentation") { BasedOn = Density.Roomy, Scale = 1.5f }).Density;
        var stage = densities.Register(new DensityDefinition("stage", "Stage") { BasedOn = presentation, Scale = 2f }).Density;
        var retuned = tokens.Theme.WithDensityScale(Density.Roomy, 1.5f);

        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, presentation)).IsEqualTo(15f);
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, stage)).IsEqualTo(30f);
        await Assert.That(retuned.Get(tokens.Gap, ThemeVariant.Light, stage)).IsEqualTo(36f);
    }

    /// <summary>Checks that a Density without a scale resolves as its base, and that a scaled Token never goes below its minimum.</summary>
    [Test]
    public async Task A_density_without_a_scale_resolves_as_its_base_and_keeps_the_minimum()
    {
        var tokens = new Tokens();
        var densities = tokens.Registry.Densities;
        var same = densities.Register(new DensityDefinition("same-as-compact", "Same as compact") { BasedOn = Density.Compact }).Density;
        var tiny = densities.Register(new DensityDefinition("tiny", "Tiny") { BasedOn = Density.Compact, Scale = 0.1f }).Density;

        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, same)).IsEqualTo(6f);
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, tiny)).IsEqualTo(0.6f);
        await Assert.That(tokens.Theme.Get(tokens.Height, ThemeVariant.Light, tiny)).IsEqualTo(24f);
        await Assert.That(tokens.Theme.Get(tokens.Border, ThemeVariant.Light, tiny)).IsEqualTo(1f);
    }

    /// <summary>Checks that explicit Token values of a Density win over its scale and that other Tokens still scale, and that a number of another type is accepted for a float Token.</summary>
    [Test]
    public async Task Explicit_token_values_win_over_the_scale()
    {
        var tokens = new Tokens();
        var definition = new DensityDefinition("grid", "Data grid") { BasedOn = Density.Compact, Scale = 0.5f };
        definition.Overrides["space.4"] = 5;
        definition.Overrides["size.control-height"] = 26d;
        var grid = tokens.Registry.Densities.Register(definition).Density;

        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, grid)).IsEqualTo(5f);
        await Assert.That(tokens.Theme.Get(tokens.Height, ThemeVariant.Light, grid)).IsEqualTo(26f);
    }

    /// <summary>Checks that a Theme can set its own multiplier or Token values for a custom Density, and that they win over the Density's own.</summary>
    [Test]
    public async Task A_theme_can_tune_a_custom_density_over_the_one_it_ships_with()
    {
        var tokens = new Tokens();
        var ultra = tokens.Registry.Densities.Register(new DensityDefinition("ultra-compact", "Ultra compact") { BasedOn = Density.Compact, Scale = 0.5f }).Density;
        var scaled = tokens.Theme.WithDensityScale(ultra, 0.55f);
        var explicitValue = tokens.Theme.With(ultra, tokens.Gap, 2f);

        await Assert.That(scaled.Get(tokens.Gap, ThemeVariant.Light, ultra)).IsEqualTo(4.4f);
        await Assert.That(scaled.GetDensityScale(ultra)).IsEqualTo(0.55f);
        await Assert.That(explicitValue.Get(tokens.Gap, ThemeVariant.Light, ultra)).IsEqualTo(2f);
    }

    /// <summary>Checks that a Token that no Theme or Density knows is reported by name, and that the Density falls back to its base.</summary>
    [Test]
    public async Task An_unknown_token_is_reported_by_name_and_the_density_falls_back_to_its_base()
    {
        var tokens = new Tokens();
        var definition = new DensityDefinition("bad-tokens", "Bad tokens") { BasedOn = Density.Compact, Scale = 0.1f };
        definition.Overrides["space.nowhere"] = 3f;

        var registration = tokens.Registry.Densities.Register(definition);

        await Assert.That(registration.IsValid).IsFalse();
        await Assert.That(registration.Messages.Count).IsEqualTo(1);
        await Assert.That(registration.Messages[0]).Contains("bad-tokens").And.Contains("space.nowhere");
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, registration.Density)).IsEqualTo(6f);
        await Assert.That(tokens.Registry.Densities.Contains(registration.Density)).IsTrue();
    }

    /// <summary>Checks that a value below the accessibility minimum of its Token is reported by name.</summary>
    [Test]
    public async Task A_value_below_the_accessibility_minimum_is_reported_by_name()
    {
        var tokens = new Tokens();
        var definition = new DensityDefinition("too-small", "Too small") { BasedOn = Density.Compact };
        definition.Overrides["size.control-height"] = 20f;

        var registration = tokens.Registry.Densities.Register(definition);

        await Assert.That(registration.IsValid).IsFalse();
        await Assert.That(registration.Messages[0]).Contains("size.control-height").And.Contains("size.hit-target-minimum");
        await Assert.That(tokens.Theme.Get(tokens.Height, ThemeVariant.Light, registration.Density)).IsEqualTo(24f);
    }

    /// <summary>Checks that an override of the wrong type, a bad scale, a bad name and an unknown base are each reported, and that every problem is reported at once.</summary>
    [Test]
    public async Task Each_other_problem_is_reported_and_all_are_reported_at_once()
    {
        var tokens = new Tokens();
        var densities = tokens.Registry.Densities;
        var wrongType = new DensityDefinition("wrong-type", "Wrong type");
        wrongType.Overrides["space.4"] = "wide";
        var everything = new DensityDefinition("everything", "Everything") { Scale = 0f };
        everything.Overrides["space.nowhere"] = 1f;
        everything.Overrides["size.control-height"] = 1f;

        await Assert.That(densities.Register(wrongType).Messages[0]).Contains("space.4").And.Contains("wide");
        await Assert.That(densities.Register(new DensityDefinition("Not Valid", "Not valid")).Messages[0]).Contains("Not Valid");
        await Assert.That(densities.Register(new DensityDefinition("no-display", " ")).Messages[0]).Contains("no-display");
        await Assert.That(densities.Register(everything).Messages.Count).IsEqualTo(3);
        await Assert.That(densities.Register(new DensityDefinition("float-scale", "Float scale") { Scale = float.NaN }).IsValid).IsFalse();
    }

    /// <summary>Checks that a base chain that loops back is reported and that the Density that closes it falls back to normal.</summary>
    [Test]
    public async Task A_cycle_in_the_base_chain_is_reported_and_the_closing_density_falls_back_to_normal()
    {
        var tokens = new Tokens();
        var densities = tokens.Registry.Densities;
        var first = densities.Register(new DensityDefinition("first", "First") { BasedOn = new Density("second"), Scale = 0.5f });
        var second = densities.Register(new DensityDefinition("second", "Second") { BasedOn = first.Density, Scale = 0.5f });
        var itself = densities.Register(new DensityDefinition("itself", "Itself") { BasedOn = new Density("itself") });

        await Assert.That(first.IsValid).IsTrue();
        await Assert.That(second.IsValid).IsFalse();
        await Assert.That(second.Messages[0]).Contains("first").And.Contains("second");
        await Assert.That(itself.IsValid).IsFalse();
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, second.Density)).IsEqualTo(8f);
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, first.Density)).IsEqualTo(4f);
    }

    /// <summary>Checks that a Density whose base is never registered resolves as normal rather than failing.</summary>
    [Test]
    public async Task A_density_whose_base_is_never_registered_resolves_as_normal()
    {
        var tokens = new Tokens();

        var orphan = tokens.Registry.Densities.Register(new DensityDefinition("orphan", "Orphan") { BasedOn = new Density("missing"), Scale = 0.5f }).Density;

        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, orphan)).IsEqualTo(4f);
    }

    /// <summary>Checks that a name cannot be registered twice, that the built-in ones are taken, and that the first registration stays.</summary>
    [Test]
    public async Task A_name_cannot_be_registered_twice()
    {
        var tokens = new Tokens();
        var densities = tokens.Registry.Densities;
        densities.Register(new DensityDefinition("grid", "Grid") { BasedOn = Density.Compact, Scale = 0.5f });

        var again = densities.Register(new DensityDefinition("grid", "Other") { BasedOn = Density.Roomy });
        var builtIn = densities.Register(new DensityDefinition("compact", "Compact") { Scale = 0.1f });

        await Assert.That(again.IsValid).IsFalse();
        await Assert.That(again.Messages[0]).Contains("grid");
        await Assert.That(builtIn.IsValid).IsFalse();
        await Assert.That(densities.GetDisplayName(new Density("grid"))).IsEqualTo("Grid");
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, Density.Compact)).IsEqualTo(6f);
        await Assert.That(densities.All.Count).IsEqualTo(4);
    }

    /// <summary>Checks that a missing definition is refused.</summary>
    [Test]
    public async Task A_missing_definition_is_refused()
    {
        var tokens = new Tokens();

        await Assert.That(() => tokens.Registry.Densities.Register(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new DensityDefinition("", "Empty")).Throws<ArgumentException>();
    }

    /// <summary>A registry with a gap and a height that follow Density, and a border that does not.</summary>
    private sealed class Tokens
    {
        /// <summary>Creates a registry with a gap and a height that follow Density, and a border that does not.</summary>
        public Tokens()
        {
            Registry = new TokenRegistry();
            Gap = Registry.Declare("space.4", 8f, "The gap.");
            var minimum = Registry.Declare("size.hit-target-minimum", 24f, "The least size of a hit target.");
            Height = Registry.Declare("size.control-height", 28f, "The height of a control.");
            Border = Registry.Declare("size.border-width", 1f, "The border width.");
            Registry.ScaleWithDensity(Gap);
            Registry.ScaleWithDensity(Height, minimum);
            Theme = Theme.Create(Registry);
        }

        /// <summary>Gets the registry.</summary>
        public TokenRegistry Registry { get; }

        /// <summary>Gets the gap Token.</summary>
        public Token<float> Gap { get; }

        /// <summary>Gets the height Token.</summary>
        public Token<float> Height { get; }

        /// <summary>Gets the border Token.</summary>
        public Token<float> Border { get; }

        /// <summary>Gets a Theme of the registry.</summary>
        public Theme Theme { get; }
    }
}
