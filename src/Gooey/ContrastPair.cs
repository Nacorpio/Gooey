namespace Gooey;

/// <summary>A text Token and the background Token it is drawn on, whose colors a Theme must keep readable.</summary>
/// <param name="Text">The Token that holds the text color.</param>
/// <param name="Background">The Token that holds the background color.</param>
/// <param name="MinimumRatio">The lowest WCAG contrast ratio the two colors may have, such as <c>4.5</c>.</param>
public readonly record struct ContrastPair(Token<Color> Text, Token<Color> Background, double MinimumRatio);
