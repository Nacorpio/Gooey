namespace Gooey.Components;

/// <summary>The Parts of a <see cref="Switch"/>, the Part Styles that style them and the Transitions between their states.</summary>
/// <remarks>
/// <para>
/// A Switch has five Parts, each an Element. <see cref="FocusRing"/> surrounds the track and is filled with
/// <c>color.focus-ring</c> in <see cref="InteractionState.FocusVisible"/> only. <see cref="Border"/> is the outline of the
/// track, <see cref="Track"/> is the track inside it and <see cref="Thumb"/> is the circle that slides along it, to the
/// start while the Switch is off and to the end while it is on, where the start is the right edge in a mirrored flow
/// direction. <see cref="Label"/> is the text beside the track.
/// </para>
/// <para>
/// The Parts declare the Style Variant <see cref="ToggleVariants.Checked"/>: the border and the track fill with the accent
/// color and the thumb is drawn in the color of text on the accent. Every state is styled by Tokens of the Gooey Theme.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var table = SwitchParts.Thumb.Resolve(GooeyTheme.Theme, ThemeVariant.Light, ToggleVariants.Checked);
/// var thumb = table[InteractionState.Idle].Fill;
/// </code>
/// </example>
public static class SwitchParts
{
    /// <summary>Gets the Part Style of the focus ring, the Box around the track that is larger by the ring width.</summary>
    public static PartStyle FocusRing { get; } = PartStyle.Create("Switch.FocusRing")
        .WithFill(GooeyTokens.Transparent)
        .WithFill(InteractionState.FocusVisible, GooeyTokens.FocusRing)
        .WithCornerRadius(GooeyTokens.RadiusFull);

    /// <summary>Gets the Part Style of the border of the track, which shows as the outline until the Switch is on.</summary>
    public static PartStyle Border { get; } = PartStyle.Create("Switch.Border")
        .WithFill(GooeyTokens.BorderStrong)
        .WithFill(InteractionState.Disabled, GooeyTokens.Border)
        .WithCornerRadius(GooeyTokens.RadiusFull)
        .WithVariant(ToggleVariants.Checked, static variant => Accent(variant));

    /// <summary>Gets the Part Style of the track, inside its border.</summary>
    public static PartStyle Track { get; } = PartStyle.Create("Switch.Track")
        .WithFill(GooeyTokens.Control)
        .WithFill(InteractionState.Hover, GooeyTokens.ControlHover)
        .WithFill(InteractionState.Pressed, GooeyTokens.ControlPressed)
        .WithFill(InteractionState.Disabled, GooeyTokens.ControlDisabled)
        .WithCornerRadius(GooeyTokens.RadiusFull)
        .WithVariant(ToggleVariants.Checked, static variant => Accent(variant));

    /// <summary>Gets the Part Style of the thumb, the circle that slides along the track.</summary>
    public static PartStyle Thumb { get; } = PartStyle.Create("Switch.Thumb")
        .WithFill(GooeyTokens.TextMuted)
        .WithFill(InteractionState.Disabled, GooeyTokens.TextDisabled)
        .WithCornerRadius(GooeyTokens.RadiusFull)
        .WithVariant(ToggleVariants.Checked, static variant => variant
            .WithFill(GooeyTokens.TextOnAccent)
            .WithFill(InteractionState.Disabled, GooeyTokens.TextOnAccent));

    /// <summary>Gets the Part Style of the label, which has the text colors of a Button's.</summary>
    public static PartStyle Label { get; } = PartStyle.Create("Switch.Label")
        .WithTextColor(GooeyTokens.Text)
        .WithTextColor(InteractionState.Disabled, GooeyTokens.TextDisabled)
        .WithTextColor(InteractionState.InactiveWindow, GooeyTokens.TextMuted)
        .WithFont(GooeyTokens.FontBody);

    /// <summary>Gets the Transitions the Switch declares: the track, the thumb and the focus ring change over a short time, and the thumb slides over <c>motion.normal</c>, which a Theme sets with its Tokens.</summary>
    public static IReadOnlyList<StyleTransition> Transitions { get; } =
    [
        new("Switch.Border", "fill", GooeyTokens.MotionFast),
        new("Switch.Track", "fill", GooeyTokens.MotionFast),
        new("Switch.Thumb", "fill", GooeyTokens.MotionFast),
        new("Switch.Thumb", "position", GooeyTokens.MotionNormal),
        new("Switch.FocusRing", "fill", GooeyTokens.MotionFast),
    ];

    /// <summary>Gives a Part the look of a track that is on: filled with the accent color, darker while hovered and pressed, and gray while disabled.</summary>
    /// <param name="variant">The Part Style of the Variant.</param>
    /// <returns>The Part Style.</returns>
    private static PartStyle Accent(PartStyle variant) => variant
        .WithFill(GooeyTokens.Accent)
        .WithFill(InteractionState.Hover, GooeyTokens.AccentHover)
        .WithFill(InteractionState.Pressed, GooeyTokens.AccentPressed)
        .WithFill(InteractionState.Disabled, GooeyTokens.TextDisabled);
}
