using System.Text.Json;
using Gooey;

/// <summary>Tests that a Theme loads from JSON into the same data as a Theme built in code, and that an invalid one is reported by Token name and falls back to its base.</summary>
public sealed class ThemeLoaderTests
{
    /// <summary>A registry with a text and a background color, a radius, a font and a duration.</summary>
    /// <returns>The registry and its Tokens.</returns>
    private static (TokenRegistry Registry, Token<Color> Text, Token<Color> Surface, Token<float> Radius, Token<Font> Body, Token<TimeSpan> Fade) Tokens()
    {
        var registry = new TokenRegistry();
        var text = registry.Declare("color.text", Color.Black, "The color of text.");
        var surface = registry.Declare("color.surface", Color.White, "The color of a surface.");
        var radius = registry.Declare("radius.md", 6f, "The corner radius of most Components.");
        var body = registry.Declare("font.body", new Font("Segoe UI", 14f), "The font of body text.");
        var fade = registry.Declare("motion.fade", TimeSpan.FromMilliseconds(150), "How long a fade takes.");
        registry.RequireContrast(text, surface);

        return (registry, text, surface, radius, body, fade);
    }

    /// <summary>Checks that a JSON Theme loads into the same values as one built in code.</summary>
    [Test]
    public async Task A_json_theme_loads_into_the_same_data_as_a_theme_built_in_code()
    {
        var (registry, text, surface, radius, body, fade) = Tokens();
        const string json = """
            {
              "name": "forest",
              "tokens": { "color.text": "#102010", "radius.md": 10, "font.body": { "family": "Inter", "size": 15 }, "motion.fade": "200ms" },
              "variants": { "dark": { "color.text": "#f0f8f0", "color.surface": "#101810" } }
            }
            """;

        var result = new ThemeLoader(registry).Load(json);

        var expected = Theme.Create(registry)
            .With(text, CssColor.ParseColor("#102010")).With(radius, 10f).With(body, new Font("Inter", 15f)).With(fade, TimeSpan.FromMilliseconds(200))
            .With(ThemeVariant.Dark, text, CssColor.ParseColor("#f0f8f0")).With(ThemeVariant.Dark, surface, CssColor.ParseColor("#101810"));
        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(result.Name).IsEqualTo("forest");
        await Assert.That(result.Theme.Get(text)).IsEqualTo(expected.Get(text));
        await Assert.That(result.Theme.Get(radius)).IsEqualTo(10f);
        await Assert.That(result.Theme.Get(body)).IsEqualTo(new Font("Inter", 15f));
        await Assert.That(result.Theme.Get(fade)).IsEqualTo(TimeSpan.FromMilliseconds(200));
        await Assert.That(result.Theme.Get(text, ThemeVariant.Dark)).IsEqualTo(expected.Get(text, ThemeVariant.Dark));
        await Assert.That(result.Theme.Get(surface, ThemeVariant.Dark)).IsEqualTo(expected.Get(surface, ThemeVariant.Dark));
    }

    /// <summary>Checks that a Theme names its base Theme and inherits what it does not set.</summary>
    [Test]
    public async Task A_json_theme_inherits_from_the_base_theme_it_names()
    {
        var (registry, _, _, radius, _, _) = Tokens();
        var baseTheme = Theme.Create(registry).With(radius, 2f);

        var result = new ThemeLoader(registry).Load("""{ "base": "square", "tokens": { } }""", name => name == "square" ? baseTheme : null);

        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(result.Theme.Base).IsSameReferenceAs(baseTheme);
        await Assert.That(result.Theme.Get(radius)).IsEqualTo(2f);
    }

    /// <summary>Checks that a Token the registry does not declare is reported by name and the Theme falls back.</summary>
    [Test]
    public async Task An_unknown_token_is_reported_by_name_and_the_theme_falls_back_to_its_base()
    {
        var (registry, _, _, radius, _, _) = Tokens();
        var baseTheme = Theme.Create(registry).With(radius, 2f);

        var result = new ThemeLoader(registry).Load("""{ "base": "square", "tokens": { "radius.mdd": 9 } }""", _ => baseTheme);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Messages.Single()).Contains("radius.mdd");
        await Assert.That(result.Theme).IsSameReferenceAs(baseTheme);
    }

    /// <summary>Checks that a value of the wrong type is reported with the name of its Token.</summary>
    [Test]
    public async Task A_value_of_the_wrong_type_is_reported_by_token_name()
    {
        var (registry, _, _, _, _, _) = Tokens();

        var result = new ThemeLoader(registry).Load("""{ "tokens": { "radius.md": "round", "color.text": 3 } }""");

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Messages.Count).IsEqualTo(2);
        await Assert.That(result.Messages.Any(static m => m.Contains("radius.md"))).IsTrue();
        await Assert.That(result.Messages.Any(static m => m.Contains("color.text"))).IsTrue();
    }

    /// <summary>Checks that text below the minimum contrast on its background is reported, in the Variant where it fails.</summary>
    [Test]
    public async Task Text_below_the_minimum_contrast_is_reported_with_both_token_names_and_the_variant()
    {
        var (registry, _, _, _, _, _) = Tokens();

        var result = new ThemeLoader(registry).Load("""{ "variants": { "dark": { "color.text": "#202020", "color.surface": "#101010" } } }""");

        await Assert.That(result.IsValid).IsFalse();
        var message = result.Messages.Single();
        await Assert.That(message).Contains("color.text");
        await Assert.That(message).Contains("color.surface");
        await Assert.That(message).Contains("dark");
    }

    /// <summary>Checks that a pair the document does not touch is not judged.</summary>
    [Test]
    public async Task A_contrast_pair_the_document_does_not_set_is_not_checked()
    {
        var (registry, text, _, _, _, _) = Tokens();
        var baseTheme = Theme.Create(registry).With(text, new Color(0.9f, 0.9f, 0.9f));

        var result = new ThemeLoader(registry).Load("""{ "base": "weak", "tokens": { "radius.md": 4 } }""", _ => baseTheme);

        await Assert.That(result.IsValid).IsTrue();
    }

    /// <summary>Checks that broken JSON never throws and gives the fallback.</summary>
    [Test]
    public async Task Broken_json_never_throws_and_gives_the_fallback_theme()
    {
        var (registry, _, _, _, _, _) = Tokens();
        var fallback = Theme.Create(registry);

        var result = new ThemeLoader(registry).Load("{ \"tokens\": ", fallback: fallback);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Messages.Count).IsEqualTo(1);
        await Assert.That(result.Theme).IsSameReferenceAs(fallback);
    }

    /// <summary>Checks that a base Theme that cannot be found is reported by name.</summary>
    [Test]
    public async Task A_base_theme_that_cannot_be_found_is_reported_by_name()
    {
        var (registry, _, _, _, _, _) = Tokens();

        var result = new ThemeLoader(registry).Load("""{ "base": "missing" }""");

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Messages.Single()).Contains("missing");
    }

    /// <summary>Checks that the schema lists every Token with its type, and that a Token declared later appears in it.</summary>
    [Test]
    public async Task The_schema_lists_every_token_and_a_token_declared_later_appears_in_it()
    {
        var (registry, _, _, _, _, _) = Tokens();
        var before = ThemeSchema.Generate(registry);

        registry.Declare("space.2", 8f, "A small space.");
        var after = ThemeSchema.Generate(registry);

        using var document = JsonDocument.Parse(after);
        var tokens = document.RootElement.GetProperty("properties").GetProperty("tokens").GetProperty("properties");
        await Assert.That(before).DoesNotContain("space.2");
        await Assert.That(tokens.GetProperty("space.2").GetProperty("description").GetString()).IsEqualTo("A small space.");
        await Assert.That(tokens.GetProperty("radius.md").GetProperty("type").GetString()).IsEqualTo("number");
        await Assert.That(tokens.GetProperty("color.text").GetProperty("type").GetString()).IsEqualTo("string");
        await Assert.That(document.RootElement.GetProperty("properties").GetProperty("variants").GetProperty("additionalProperties").GetProperty("properties").TryGetProperty("space.2", out _)).IsTrue();
    }

    /// <summary>Checks that a custom converter loads a Token type the built-in ones do not read.</summary>
    [Test]
    public async Task A_custom_converter_loads_a_token_type_the_built_in_ones_do_not_read()
    {
        var registry = new TokenRegistry();
        var pair = registry.Declare("pair.icon", new Pair(16f, 16f), "An icon pair.");
        var loader = new ThemeLoader(registry);
        loader.Converters.Add(new PairConverter());

        var result = loader.Load("""{ "tokens": { "pair.icon": [24, 32] } }""");

        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(result.Theme.Get(pair)).IsEqualTo(new Pair(24f, 32f));
    }

    /// <summary>Two numbers, as a Token type the built-in converters do not read.</summary>
    /// <param name="First">The first number.</param>
    /// <param name="Second">The second number.</param>
    private readonly record struct Pair(float First, float Second);

    /// <summary>Reads a pair from an array of two numbers.</summary>
    private sealed class PairConverter : IThemeValueConverter
    {
        /// <inheritdoc/>
        public Type ValueType => typeof(Pair);

        /// <inheritdoc/>
        public bool TryRead(JsonElement element, out object value, out string error)
        {
            value = default(Pair);
            error = "A pair is an array of two numbers.";
            if (element.ValueKind != JsonValueKind.Array || element.GetArrayLength() != 2)
                return false;

            value = new Pair(element[0].GetSingle(), element[1].GetSingle());

            return true;
        }

        /// <inheritdoc/>
        public void WriteSchema(Utf8JsonWriter writer)
        {
            writer.WriteString("type", "array");
        }
    }
}
