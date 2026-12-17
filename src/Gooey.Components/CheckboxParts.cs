namespace Gooey.Components;

/// <summary>The Parts of a <see cref="Checkbox"/>, the Part Styles that style them and the Transitions between their states.</summary>
/// <remarks>
/// <para>
/// A Checkbox has five Parts, each an Element. <see cref="FocusRing"/> surrounds the box and is filled with
/// <c>color.focus-ring</c> in <see cref="InteractionState.FocusVisible"/> only. <see cref="Border"/> is the box, which is
/// the outline while the Checkbox is unchecked, and <see cref="Face"/> is the box inside it. <see cref="Glyph"/> is the
/// check mark, or the dash when the value is mixed, and <see cref="Label"/> is the text beside the box.
/// </para>
/// <para>
/// The Parts declare the Style Variants <see cref="ToggleVariants.Checked"/> and <see cref="ToggleVariants.Mixed"/>, which
/// look the same: the border and the face fill with the accent color, and the glyph is drawn in the color of text on the
/// accent. Unchecked, the glyph is transparent. Every state is styled by Tokens of the Gooey Theme, so a Theme restyles
/// the Checkbox by setting Tokens.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var table = CheckboxParts.Face.Resolve(GooeyTheme.Theme, ThemeVariant.Light, ToggleVariants.Checked);
/// var hovered = table[InteractionState.Hover].Fill;
/// </code>
/// </example>
public static class CheckboxParts
{
    /// <summary>Gets the Part Style of the focus ring, the Box around the checkbox that is larger by the ring width.</summary>
    public static PartStyle FocusRing { get; } = PartStyle.Create("Checkbox.FocusRing")
        .WithFill(GooeyTokens.Transparent)
        .WithFill(InteractionState.FocusVisible, GooeyTokens.FocusRing)
        .WithCornerRadius(GooeyTokens.RadiusMd);

    /// <summary>Gets the Part Style of the border of the box, which shows as the outline until the Checkbox is checked.</summary>
    public static PartStyle Border { get; } = PartStyle.Create("Checkbox.Border")
        .WithFill(GooeyTokens.BorderStrong)
        .WithFill(InteractionState.Disabled, GooeyTokens.Border)
        .WithCornerRadius(GooeyTokens.RadiusSm)
        .WithVariant(ToggleVariants.Checked, static variant => Accent(variant))
        .WithVariant(ToggleVariants.Mixed, static variant => Accent(variant));

    /// <summary>Gets the Part Style of the face of the box, inside its border.</summary>
    public static PartStyle Face { get; } = PartStyle.Create("Checkbox.Face")
        .WithFill(GooeyTokens.Control)
        .WithFill(InteractionState.Hover, GooeyTokens.ControlHover)
        .WithFill(InteractionState.Pressed, GooeyTokens.ControlPressed)
        .WithFill(InteractionState.Disabled, GooeyTokens.ControlDisabled)
        .WithCornerRadius(GooeyTokens.RadiusSm)
        .WithVariant(ToggleVariants.Checked, static variant => Accent(variant))
        .WithVariant(ToggleVariants.Mixed, static variant => Accent(variant));

    /// <summary>Gets the Part Style of the check mark or dash, which is transparent until the Checkbox is checked or mixed.</summary>
    public static PartStyle Glyph { get; } = PartStyle.Create("Checkbox.Glyph")
        .WithTextColor(GooeyTokens.Transparent)
        .WithVariant(ToggleVariants.Checked, static variant => variant.WithTextColor(GooeyTokens.TextOnAccent))
        .WithVariant(ToggleVariants.Mixed, static variant => variant.WithTextColor(GooeyTokens.TextOnAccent));

    /// <summary>Gets the Part Style of the label, which has the text colors of a Button's.</summary>
    public static PartStyle Label { get; } = PartStyle.Create("Checkbox.Label")
        .WithTextColor(GooeyTokens.Text)
        .WithTextColor(InteractionState.Disabled, GooeyTokens.TextDisabled)
        .WithTextColor(InteractionState.InactiveWindow, GooeyTokens.TextMuted)
        .WithFont(GooeyTokens.FontBody);

    /// <summary>Gets the Transitions the Checkbox declares: the box, the check mark and the focus ring change over a short time, which a Theme sets with <c>motion.fast</c>.</summary>
    public static IReadOnlyList<StyleTransition> Transitions { get; } =
    [
        new("Checkbox.Border", "fill", GooeyTokens.MotionFast),
        new("Checkbox.Face", "fill", GooeyTokens.MotionFast),
        new("Checkbox.Glyph", "text-color", GooeyTokens.MotionFast),
        new("Checkbox.FocusRing", "fill", GooeyTokens.MotionFast),
    ];

    /// <summary>Gives a Part the look of a box that is on: filled with the accent color, darker while hovered and pressed, and gray while disabled.</summary>
    /// <param name="variant">The Part Style of the Variant.</param>
    /// <returns>The Part Style.</returns>
    private static PartStyle Accent(PartStyle variant) => variant
        .WithFill(GooeyTokens.Accent)
        .WithFill(InteractionState.Hover, GooeyTokens.AccentHover)
        .WithFill(InteractionState.Pressed, GooeyTokens.AccentPressed)
        .WithFill(InteractionState.Disabled, GooeyTokens.TextDisabled);
}
