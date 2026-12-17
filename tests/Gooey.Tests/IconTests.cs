using Gooey;
using Gooey.Components;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests the Icon Component through the headless window: that it draws the glyph of an icon name through the glyph atlas at any size, that the icon font is a Token, that its Slot takes any Element, and what it declares for the Automation Tree.</summary>
[NotInParallel]
public sealed class IconTests
{
    /// <summary>The font family of the fake fonts.</summary>
    private const string Family = "Fake";

    /// <summary>Checks that the Lucide set knows the icons by name, and gives each its one character in the private use area.</summary>
    [Test]
    public async Task The_lucide_set_maps_names_to_one_private_use_character()
    {
        var found = LucideIconSet.Instance.TryGetGlyph("check", out var check);
        var missing = LucideIconSet.Instance.TryGetGlyph("no-such-icon", out var none);

        await Assert.That(found).IsTrue();
        await Assert.That(check!.Length).IsEqualTo(1);
        await Assert.That((int)check[0]).IsEqualTo(0xE06C);
        await Assert.That(missing).IsFalse();
        await Assert.That(none).IsNull();
        await Assert.That(LucideIconSet.Instance.Count).IsGreaterThan(1000);
    }

    /// <summary>Checks that an Icon draws one Glyph Run in the icon font, whose glyph is the one of the name, at the size of the Token.</summary>
    [Test]
    public async Task An_icon_draws_the_glyph_of_its_name_in_the_icon_font()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        scene.Window.Mount(Icon.Create, new IconProps("check"));
        scene.RenderFrames();

        var run = gpu.LastFrame.GlyphRuns.ToArray().Single();
        var glyphs = gpu.LastFrame.Glyphs.ToArray();

        await Assert.That(run.Face.Family).IsEqualTo(Family);
        await Assert.That(run.Size).IsEqualTo(16f);
        await Assert.That(run.Count).IsEqualTo(1);
        await Assert.That((int)glyphs[run.Start].Id).IsEqualTo(0xE06C);
        await Assert.That(run.Color).IsEqualTo(ComponentSheet.MakeTheme(Family).Get(GooeyTokens.Text, ThemeVariant.Light));
    }

    /// <summary>Checks that the size of an Icon is the size of its Slot, in a layout, and the em size of its glyph.</summary>
    /// <param name="size">The size the caller asks for.</param>
    [Test]
    [Arguments(12f)]
    [Arguments(16f)]
    [Arguments(32f)]
    public async Task An_icon_is_as_large_as_asked(float size)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        var host = scene.Window.AddBox(new Rect(0f, 0f, 100f, 60f), Color.White);
        host.Layout = new FlexLayout { Alignment = LayoutAlignment.Start };
        var icon = host.Mount(Icon.Create, new IconProps("star") { Size = size });
        scene.RenderFrames();

        await Assert.That(gpu.LastFrame.GlyphRuns.ToArray().Single().Size).IsEqualTo(size);
        await Assert.That(icon.LayoutBounds.Width).IsGreaterThanOrEqualTo(size);
        await Assert.That(icon.LayoutBounds.Height).IsGreaterThanOrEqualTo(size);
    }

    /// <summary>Checks that a Style Variant sets the color of the glyph from its Token.</summary>
    /// <param name="variantName">The name of the Variant.</param>
    /// <param name="tokenName">The name of the Token the glyph is drawn in.</param>
    [Test]
    [Arguments("muted", "color.text-muted")]
    [Arguments("accent", "color.accent-text")]
    [Arguments("danger", "color.danger-text")]
    [Arguments("success", "color.success-text")]
    [Arguments("warning", "color.warning-text")]
    public async Task A_style_variant_draws_the_glyph_in_its_color_role(string variantName, string tokenName)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        scene.Window.Mount(Icon.Create, new IconProps("star") { Variant = new StyleVariant(variantName) });
        scene.RenderFrames();
        var theme = ComponentSheet.MakeTheme(Family);
        var token = GooeyTokens.Registry.Tokens.OfType<Token<Color>>().Single(candidate => candidate.Name == tokenName);

        await Assert.That(gpu.LastFrame.GlyphRuns.ToArray().Single().Color).IsEqualTo(theme.Get(token, ThemeVariant.Light));
    }

    /// <summary>Checks that a Theme changes the icon set by setting the icon font Token, also after the Icon is mounted.</summary>
    [Test]
    public async Task A_theme_changes_the_icon_font_through_its_token()
    {
        var gpu = new RecordingGpuBackend();
        var theme = new Signal<Theme>(ComponentSheet.MakeTheme(Family));
        var environment = EnvironmentValues.Empty.WithTheme(theme);
        using var scene = new FakeFontScene(gpu, environment, size: new PixelSize(100, 60));
        scene.Window.Mount(Icon.Create, new IconProps("star"));
        scene.RenderFrames();
        var before = gpu.LastFrame.GlyphRuns.ToArray().Single();

        theme.Value = ComponentSheet.MakeTheme(Family).Derive().With(GooeyTokens.FontIcon, new Font("Fake Bold", 24f));
        scene.RenderFrames();
        var after = gpu.LastFrame.GlyphRuns.ToArray().Single();

        await Assert.That(before.Face.Family).IsEqualTo(Family);
        await Assert.That(after.Face.Family).IsEqualTo("Fake Bold");
        await Assert.That(after.Size).IsEqualTo(24f);
    }

    /// <summary>Checks that an app replaces the names of the icons by providing its own icon set in the Environment.</summary>
    [Test]
    public async Task An_icon_set_in_the_environment_replaces_the_names()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(ComponentSheet.MakeTheme(Family)).With<IIconSet>(new OneIconSet()), size: new PixelSize(100, 60));
        scene.Window.Mount(Icon.Create, new IconProps("only"));
        scene.RenderFrames();

        await Assert.That((int)gpu.LastFrame.Glyphs.ToArray()[gpu.LastFrame.GlyphRuns.ToArray().Single().Start].Id).IsEqualTo('Q');
    }

    /// <summary>Checks that an Element in the Slot replaces the glyph, and that no name is looked up.</summary>
    [Test]
    public async Task Any_element_in_the_slot_replaces_the_glyph()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        scene.Window.Mount(Icon.Create, IconProps.FromContent(static slot => slot.AddBox(new Rect(0f, 0f, 10f, 10f), Color.White)));
        scene.RenderFrames();

        await Assert.That(gpu.LastFrame.GlyphRuns.Length).IsEqualTo(0);
        await Assert.That(gpu.LastFrame.Quads.ToArray().Count(static quad => quad.Color == Color.White)).IsEqualTo(1);
    }

    /// <summary>Checks that an icon that is not in the set fails to mount, with its name in the message.</summary>
    [Test]
    public async Task An_unknown_icon_name_fails_with_the_name()
    {
        using var scene = Open(new RecordingGpuBackend());

        var exception = Assert.Throws<ArgumentException>(() => scene.Window.Mount(Icon.Create, new IconProps("no-such-icon")));

        await Assert.That(exception.Message).Contains("no-such-icon");
    }

    /// <summary>Checks that an Icon is decorative unless it has a label, which makes it an image with that name.</summary>
    [Test]
    public async Task An_icon_is_decorative_unless_it_has_a_label()
    {
        await Assert.That(new IconProps("star").Automation).IsEqualTo(default(AutomationDeclaration));
        await Assert.That(new IconProps("star") { Label = "Favorite" }.Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Image, "Favorite", AutomationStates.None));
    }

    /// <summary>Checks that the Lucide font file ships with its license, and that registering it makes the family findable without installing it.</summary>
    [Test]
    public async Task The_font_file_ships_with_its_license_and_registers_with_the_font_system()
    {
        var registered = LucideFont.Register();
        var found = FontFiles.TryGet(LucideFont.Family, out var file);

        await Assert.That(registered).IsTrue();
        await Assert.That(found).IsTrue();
        await Assert.That(file!.Value.Path).IsEqualTo(LucideFont.FilePath);
        await Assert.That(File.Exists(LucideFont.FilePath)).IsTrue();
        await Assert.That(File.ReadAllText(Path.Combine(Path.GetDirectoryName(LucideFont.FilePath)!, "LICENSE-lucide.txt"))).Contains("ISC License");
    }

    /// <summary>Helper: opens a scene in the Gooey Theme with fake fonts, whose icon font is the fake font too.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(RecordingGpuBackend gpu) =>
        new(gpu, EnvironmentValues.Empty.WithTheme(ComponentSheet.MakeTheme(Family)), size: new PixelSize(100, 60));

    /// <summary>An icon set with one icon.</summary>
    private sealed class OneIconSet : IIconSet
    {
        /// <inheritdoc/>
        public bool TryGetGlyph(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? glyph)
        {
            glyph = name == "only" ? "Q" : null;

            return glyph is not null;
        }
    }
}
