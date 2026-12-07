namespace Gooey;

/// <summary>The appearance of one Part in one combination of states, with the Tokens already read.</summary>
/// <param name="Fill">The fill color, or <see langword="null"/> when the Part Style sets none.</param>
/// <param name="CornerRadius">The corner radius, in physical pixels, or <see langword="null"/> when the Part Style sets none.</param>
/// <param name="TextColor">The text color, or <see langword="null"/> when the Part Style sets none.</param>
/// <param name="Font">The font, or <see langword="null"/> when the Part Style sets none.</param>
public readonly record struct ResolvedStyle(Color? Fill, float? CornerRadius, Color? TextColor, Font? Font);
