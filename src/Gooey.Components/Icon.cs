namespace Gooey.Components;

/// <summary>The Icon Component: a glyph of the icon font, drawn crisply at any size through the glyph atlas, or any Element of the caller.</summary>
/// <remarks>
/// <para>
/// An Icon is a Slot of <see cref="IconProps.Size"/> that holds one Text in the icon font. The font is the <c>font.icon</c>
/// Token, so a Theme changes the icon set by setting it, and the name is looked up in the <see cref="IIconSet"/> of the
/// Environment, which is <see cref="LucideIconSet"/> unless an app provides another. Glyphs go through the same Glyph
/// Atlas as text, so an icon is as sharp as a letter at every size and Density, needs no vector renderer, and costs one
/// glyph in a draw list.
/// </para>
/// <para>
/// Instead of a glyph, <see cref="IconProps.Content"/> puts any Element in the Slot, such as an Image. The color of a glyph
/// follows the Style Variants of <see cref="IconVariants"/>. <see cref="AddGlyph(ComponentSetup, Element, string, float?, PartStyle, StyleVariant)"/> draws the same glyph inside any
/// Element, which is how <see cref="Button"/> shows an icon in its own color.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var check = window.Mount(Icon.Create, new IconProps("check") { Variant = IconVariants.Success, Size = 20f });
/// check.Position = new Point(16f, 16f);
/// </code>
/// </example>
public static class Icon
{
    /// <summary>Adds the Elements of an Icon.</summary>
    /// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
    /// <param name="props">The values the caller gives the Icon.</param>
    /// <returns>The Slot, which is as large as <see cref="IconProps.Size"/> and holds the glyph or the Element of the caller.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/> or <paramref name="props"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The icon set has no icon named <see cref="IconProps.Name"/>, and <see cref="IconProps.Content"/> is not set.</exception>
    public static Element Create(ComponentSetup setup, IconProps props)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(props);

        var size = props.Size ?? setup.Read(GooeyTokens.SizeIcon);

        var slot = setup.AddGroup();
        slot.Layout = new FlexLayout { Alignment = LayoutAlignment.Center, Justification = LayoutDistribution.Center };
        slot.SetLayoutValue(FlexLayout.MinWidth, size);
        slot.SetLayoutValue(FlexLayout.MinHeight, size);

        if (props.Content is { } content)
            content(slot);
        else
            AddGlyph(setup, slot, props.Name, props.Size, IconParts.Glyph, props.Variant);

        return slot;
    }

    /// <summary>Adds the glyph of an icon to an Element, styled by a Part Style, which follows the icon font Token.</summary>
    /// <param name="setup">The setup of the Component that adds the glyph.</param>
    /// <param name="parent">The Element to add the glyph to.</param>
    /// <param name="name">The name of the icon in the icon set.</param>
    /// <param name="size">The em size of the glyph in logical pixels, or <see langword="null"/> for the size of the <c>font.icon</c> Token.</param>
    /// <param name="part">The Part Style of the glyph, whose text color it takes.</param>
    /// <param name="variant">The Style Variant of the Part.</param>
    /// <returns>The Styler of the glyph, for a Behavior that sets its states.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/>, <paramref name="name"/> or <paramref name="part"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The icon set has no icon named <paramref name="name"/>.</exception>
    public static PartStyler AddGlyph(ComponentSetup setup, Element parent, string name, float? size, PartStyle part, StyleVariant variant) =>
        AddGlyph(setup, parent, name, size, part, variant, out _);

    /// <summary>Adds the glyph of an icon to an Element, styled by a Part Style, and gives the Text that draws it.</summary>
    /// <param name="setup">The setup of the Component that adds the glyph.</param>
    /// <param name="parent">The Element to add the glyph to.</param>
    /// <param name="name">The name of the icon in the icon set.</param>
    /// <param name="size">The em size of the glyph in logical pixels, or <see langword="null"/> for the size of the <c>font.icon</c> Token.</param>
    /// <param name="part">The Part Style of the glyph, whose text color it takes.</param>
    /// <param name="variant">The Style Variant of the Part.</param>
    /// <param name="glyph">The Text that draws the glyph, whose <see cref="Text.Content"/> a Component may change to show another icon of the same set.</param>
    /// <returns>The Styler of the glyph, for a Behavior that sets its states.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/>, <paramref name="name"/> or <paramref name="part"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The icon set has no icon named <paramref name="name"/>.</exception>
    public static PartStyler AddGlyph(ComponentSetup setup, Element parent, string name, float? size, PartStyle part, StyleVariant variant, out Text glyph)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(part);

        var characters = GetGlyph(setup, name);
        var font = setup.Read(GooeyTokens.FontIcon);
        glyph = parent.AddText(default, characters, new Font(font.Family, size ?? font.Size), Color.Black);
        var styler = setup.Style(glyph, part, variant);

        parent.Bind(setup.Watch(GooeyTokens.FontIcon), new GlyphFont(glyph, size), static (target, token) => target.Apply(token));

        return styler;
    }

    /// <summary>Finds the text that draws an icon, in the icon set of the Environment.</summary>
    /// <param name="setup">The setup of the Component, whose Environment may provide an <see cref="IIconSet"/>.</param>
    /// <param name="name">The name of the icon.</param>
    /// <returns>The text, one character of the icon font.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/> or <paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The icon set has no icon named <paramref name="name"/>.</exception>
    public static string GetGlyph(ComponentSetup setup, string name)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(name);

        LucideFont.Register();

        var set = setup.Environment.TryGet<IIconSet>(out var provided) ? provided : LucideIconSet.Instance;

        return set.TryGetGlyph(name, out var glyph) ? glyph : throw new ArgumentException($"The icon set has no icon named '{name}'.", nameof(name));
    }

    /// <summary>Sets the font of a glyph from the icon font Token, again when a Theme changes it.</summary>
    private sealed class GlyphFont
    {
        /// <summary>The glyph.</summary>
        private Text _text;

        /// <summary>The em size the caller asked for, or <see langword="null"/> for the size of the Token.</summary>
        private readonly float? _size;

        /// <summary>Creates the font of a glyph.</summary>
        /// <param name="text">The glyph.</param>
        /// <param name="size">The em size the caller asked for, or <see langword="null"/> for the size of the Token.</param>
        public GlyphFont(Text text, float? size)
        {
            _text = text;
            _size = size;
        }

        /// <summary>Writes the font of the Token, in the size of the caller.</summary>
        /// <param name="token">The value of the <c>font.icon</c> Token.</param>
        public void Apply(Font token) => _text.Font = new Font(token.Family, _size ?? token.Size);
    }
}
