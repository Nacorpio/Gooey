using System.Reflection;
using System.Runtime.CompilerServices;
using Gooey;
using Gooey.Components;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that the Gooey Theme defines the whole Token set in the three Theme Variants, that it passes the validation every Theme passes, and that a Theme made from it restyles only what reads the Tokens it changes.</summary>
public sealed class GooeyThemeTests
{
    /// <summary>The Theme Variants the Gooey Theme defines.</summary>
    private static readonly ThemeVariant[] _variants = [ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.HighContrast];

    /// <summary>Checks that the shipped Theme file loads without a problem, so it passes the contrast check of every pair.</summary>
    [Test]
    public async Task The_gooey_theme_file_loads_and_passes_validation()
    {
        var result = GooeyTheme.Load();

        await Assert.That(result.Messages).IsEmpty();
        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(result.Name).IsEqualTo("gooey");
    }

    /// <summary>Checks that every text and background pair that the registry requires has its minimum contrast in every Theme Variant.</summary>
    [Test]
    public async Task Every_text_and_background_pair_has_its_minimum_contrast_in_every_theme_variant()
    {
        var failures = new List<string>();
        foreach (var pair in GooeyTokens.Registry.ContrastPairs)
        {
            foreach (var variant in _variants)
            {
                var ratio = Contrast.Wcag(GooeyTheme.Theme.Get(pair.Text, variant), GooeyTheme.Theme.Get(pair.Background, variant)).Ratio;
                if (ratio < pair.MinimumRatio)
                    failures.Add($"{pair.Text.Name} on {pair.Background.Name} in {variant.Name}: {ratio:F2}");
            }
        }

        await Assert.That(GooeyTokens.Registry.ContrastPairs.Count).IsGreaterThan(20);
        await Assert.That(string.Join("; ", failures)).IsEqualTo("");
    }

    /// <summary>Checks that the Theme sets every color Token in every Theme Variant, so no Variant falls back to a default by accident.</summary>
    [Test]
    public async Task The_theme_sets_every_color_token_in_every_theme_variant()
    {
        var missing = new List<string>();
        foreach (var token in GooeyTokens.Registry.Tokens.OfType<Token<Color>>())
        {
            foreach (var variant in _variants)
            {
                if (!GooeyTheme.Theme.TryGet(token, variant, out _))
                    missing.Add($"{token.Name} in {variant.Name}");
            }
        }

        await Assert.That(string.Join("; ", missing)).IsEqualTo("");
    }

    /// <summary>Checks that the Tokens cover the roles the spec lists: colors, spacing, radii, a type ramp, elevation and motion.</summary>
    [Test]
    public async Task The_tokens_cover_colors_spacing_radii_a_type_ramp_elevation_and_motion()
    {
        var names = GooeyTokens.Registry.Tokens.Select(static token => token.Name).ToArray();

        foreach (var prefix in new[] { "color.", "space.", "radius.", "font.", "elevation.", "motion.", "size." })
            await Assert.That(names.Any(name => name.StartsWith(prefix, StringComparison.Ordinal))).IsTrue();

        await Assert.That(names.Length).IsEqualTo(names.Distinct().Count());
    }

    /// <summary>Checks that hit targets and the spacing scale have the values Density and accessibility rely on.</summary>
    [Test]
    public async Task The_spacing_scale_rises_and_the_hit_target_minimum_is_at_least_24_pixels()
    {
        var theme = GooeyTheme.Theme;
        var steps = new[] { GooeyTokens.Space0, GooeyTokens.Space1, GooeyTokens.Space2, GooeyTokens.Space3, GooeyTokens.Space4, GooeyTokens.Space5, GooeyTokens.Space6, GooeyTokens.Space7, GooeyTokens.Space8 };

        var values = steps.Select(token => theme.Get(token)).ToArray();

        await Assert.That(values.Zip(values.Skip(1), static (a, b) => b > a).All(static rises => rises)).IsTrue();
        await Assert.That(theme.Get(GooeyTokens.SizeHitTargetMinimum)).IsGreaterThanOrEqualTo(24f);
        await Assert.That(theme.Get(GooeyTokens.SizeControlHeight)).IsGreaterThanOrEqualTo(theme.Get(GooeyTokens.SizeHitTargetMinimum));
    }

    /// <summary>Checks that a Theme that inherits from the Gooey Theme and overrides one Token restyles only what reads that Token.</summary>
    [Test]
    public async Task A_theme_that_overrides_one_token_restyles_only_what_reads_it()
    {
        var gold = new Color(1f, 0.8f, 0f);
        var theme = new Signal<Theme>(GooeyTheme.Theme);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(theme));
        var accentWrites = 0;
        var borderWrites = 0;
        var boxes = scene.Window.Mount(
            (setup, _) =>
            {
                setup.Watch(GooeyTokens.Accent).Subscribe(scene, (_, _) => accentWrites++);
                setup.Watch(GooeyTokens.Border).Subscribe(scene, (_, _) => borderWrites++);
                var root = setup.AddBox(new Rect(0f, 0f, 16f, 8f), Color.Black);
                root.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black).BindFill(setup.Watch(GooeyTokens.Accent));
                root.AddBox(new Rect(8f, 0f, 8f, 8f), Color.Black).BindFill(setup.Watch(GooeyTokens.Border));

                return root;
            },
            0);
        scene.RenderFrames();
        var before = gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray();

        theme.Value = GooeyTheme.Theme.Derive().With(GooeyTokens.Accent, gold);
        scene.RenderFrames();
        var after = gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray();

        await Assert.That(after[1]).IsEqualTo(gold);
        await Assert.That(after[2]).IsEqualTo(before[2]);
        await Assert.That(accentWrites).IsEqualTo(1);
        await Assert.That(borderWrites).IsEqualTo(0);
        GC.KeepAlive(boxes);
    }

    /// <summary>Checks that the core package grants no access to its internals to Gooey.Components, so built-in Components can only use public API.</summary>
    [Test]
    public async Task The_core_package_grants_no_internals_access_to_the_components_package()
    {
        var friends = typeof(Theme).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>().Select(static attribute => attribute.AssemblyName).ToArray();

        await Assert.That(friends.Any(static name => name.StartsWith("Gooey.Components", StringComparison.Ordinal))).IsFalse();
    }
}
