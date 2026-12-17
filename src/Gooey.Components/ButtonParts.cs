namespace Gooey.Components;

/// <summary>The Parts of a <see cref="Button"/>, the Part Styles that style them and the Transitions between their states.</summary>
/// <remarks>
/// <para>
/// A Button has four Parts, each an Element. <see cref="FocusRing"/> is the outermost Box and is the focus ring, which
/// is filled with <c>color.focus-ring</c> in <see cref="InteractionState.FocusVisible"/> only, so a click shows no ring
/// and keyboard navigation does. <see cref="Root"/> is the face inside it, and <see cref="Label"/> is the text. The
/// optional icon sits in a Slot before the label, which has no Style of its own; the glyph of an icon named by
/// <see cref="ButtonProps.IconName"/> is the Part <see cref="Glyph"/>.
/// </para>
/// <para>
/// <see cref="Root"/> and <see cref="Label"/> declare the Style Variants of <see cref="ButtonVariants"/>. Every state
/// (hover, pressed, focus, focus-visible, disabled and inactive window) is styled by Tokens of the Gooey Theme, so a Theme
/// restyles the Button by setting Tokens. Where a state sets no value, the idle value applies.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var table = ButtonParts.Root.Resolve(GooeyTheme.Theme, ThemeVariant.Dark, ButtonVariants.Primary);
/// var hovered = table[InteractionState.Hover].Fill;
/// </code>
/// </example>
public static class ButtonParts
{
    /// <summary>Gets the Part Style of the focus ring, the Box behind the face that is larger by the ring width.</summary>
    public static PartStyle FocusRing { get; } = PartStyle.Create("Button.FocusRing")
        .WithFill(GooeyTokens.Transparent)
        .WithFill(InteractionState.FocusVisible, GooeyTokens.FocusRing)
        .WithCornerRadius(GooeyTokens.RadiusLg);

    /// <summary>Gets the Part Style of the face of the Button, with a look for each of the Style Variants of <see cref="ButtonVariants"/>.</summary>
    public static PartStyle Root { get; } = PartStyle.Create("Button.Root")
        .WithFill(GooeyTokens.Control)
        .WithFill(InteractionState.Hover, GooeyTokens.ControlHover)
        .WithFill(InteractionState.Pressed, GooeyTokens.ControlPressed)
        .WithFill(InteractionState.Disabled, GooeyTokens.ControlDisabled)
        .WithCornerRadius(GooeyTokens.RadiusMd)
        .WithVariant(ButtonVariants.Secondary, static variant => variant)
        .WithVariant(ButtonVariants.Primary, static variant => variant
            .WithFill(GooeyTokens.Accent)
            .WithFill(InteractionState.Hover, GooeyTokens.AccentHover)
            .WithFill(InteractionState.Pressed, GooeyTokens.AccentPressed))
        .WithVariant(ButtonVariants.Danger, static variant => variant
            .WithFill(GooeyTokens.Danger)
            .WithFill(InteractionState.Hover, GooeyTokens.DangerHover)
            .WithFill(InteractionState.Pressed, GooeyTokens.DangerPressed))
        .WithVariant(ButtonVariants.Ghost, static variant => variant
            .WithFill(GooeyTokens.Transparent)
            .WithFill(InteractionState.Disabled, GooeyTokens.Transparent));

    /// <summary>Gets the Part Style of the label of the Button, with the text color of each of the Style Variants of <see cref="ButtonVariants"/>.</summary>
    public static PartStyle Label { get; } = CreateText("Button.Label").WithFont(GooeyTokens.FontBody);

    /// <summary>Gets the Part Style of the glyph of an icon named by <see cref="ButtonProps.IconName"/>, which has the text colors of <see cref="Label"/> and keeps the icon font.</summary>
    public static PartStyle Glyph { get; } = CreateText("Button.Glyph");

    /// <summary>Gets the Transitions the Button declares: the face, the label and the focus ring change over a short time, which a Theme sets with <c>motion.fast</c>.</summary>
    public static IReadOnlyList<StyleTransition> Transitions { get; } =
    [
        new("Button.Root", "fill", GooeyTokens.MotionFast),
        new("Button.Label", "text-color", GooeyTokens.MotionFast),
        new("Button.FocusRing", "fill", GooeyTokens.MotionFast),
        new("Button.Glyph", "text-color", GooeyTokens.MotionFast),
    ];

    /// <summary>Makes a Part Style that sets only the text color of a Button's text, with a color for each Style Variant.</summary>
    /// <param name="name">The name of the Part.</param>
    /// <returns>The Part Style.</returns>
    private static PartStyle CreateText(string name) => PartStyle.Create(name)
        .WithTextColor(GooeyTokens.Text)
        .WithTextColor(InteractionState.Disabled, GooeyTokens.TextDisabled)
        .WithTextColor(InteractionState.InactiveWindow, GooeyTokens.TextMuted)
        .WithVariant(ButtonVariants.Secondary, static variant => variant)
        .WithVariant(ButtonVariants.Primary, static variant => variant
            .WithTextColor(GooeyTokens.TextOnAccent)
            .WithTextColor(InteractionState.InactiveWindow, GooeyTokens.TextOnAccent))
        .WithVariant(ButtonVariants.Danger, static variant => variant
            .WithTextColor(GooeyTokens.TextOnDanger)
            .WithTextColor(InteractionState.InactiveWindow, GooeyTokens.TextOnDanger))
        .WithVariant(ButtonVariants.Ghost, static variant => variant);
}
