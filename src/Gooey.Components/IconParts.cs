namespace Gooey.Components;

/// <summary>The Parts of an <see cref="Icon"/>, the Part Style that styles its glyph and the Transitions it declares.</summary>
/// <remarks>
/// <para>
/// An Icon has one styled Part, <see cref="Glyph"/>, the Text that draws the icon in the icon font. Its color follows the
/// Style Variants of <see cref="IconVariants"/>. The Slot of an Icon has no Style of its own: an Element a caller puts
/// there is styled by its caller.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var table = IconParts.Glyph.Resolve(GooeyTheme.Theme, ThemeVariant.Dark, IconVariants.Danger);
/// var color = table[InteractionState.Idle].TextColor;
/// </code>
/// </example>
public static class IconParts
{
    /// <summary>Gets the Part Style of the glyph, with the text color of each of the Style Variants of <see cref="IconVariants"/>.</summary>
    public static PartStyle Glyph { get; } = PartStyle.Create("Icon.Glyph")
        .WithTextColor(GooeyTokens.Text)
        .WithTextColor(InteractionState.Disabled, GooeyTokens.TextDisabled)
        .WithVariant(IconVariants.Muted, static variant => variant.WithTextColor(GooeyTokens.TextMuted))
        .WithVariant(IconVariants.Accent, static variant => variant.WithTextColor(GooeyTokens.AccentText))
        .WithVariant(IconVariants.Danger, static variant => variant.WithTextColor(GooeyTokens.DangerText))
        .WithVariant(IconVariants.Success, static variant => variant.WithTextColor(GooeyTokens.SuccessText))
        .WithVariant(IconVariants.Warning, static variant => variant.WithTextColor(GooeyTokens.WarningText));
}
