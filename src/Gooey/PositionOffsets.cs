namespace Gooey;

/// <summary>How far a positioned Element is from the edges of its reference, in physical pixels and logical directions, where <see langword="null"/> leaves an edge free.</summary>
/// <param name="Start">The distance of the start edge from the start edge of the reference, which is where lines of its flow start, or <see langword="null"/> for none.</param>
/// <param name="Top">The distance of the top edge below the top edge of the reference, or <see langword="null"/> for none.</param>
/// <param name="End">The distance of the end edge from the end edge of the reference, or <see langword="null"/> for none.</param>
/// <param name="Bottom">The distance of the bottom edge above the bottom edge of the reference, or <see langword="null"/> for none.</param>
/// <remarks>
/// <para>
/// For a <see cref="Positioning.Relative"/> Element, <see cref="Start"/> moves it toward the end and <see cref="End"/> toward
/// the start, and <see cref="Start"/> wins where both are set, as does <see cref="Top"/>. For an
/// <see cref="Positioning.Absolute"/> or <see cref="Positioning.Fixed"/> Element, an edge that is set puts that edge there,
/// two edges on one axis give it that size when it has none, and an axis with no edge keeps the position the Element was
/// given. The default value leaves every edge free.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// badge.Positioning = Positioning.Absolute;
/// badge.Offsets = new PositionOffsets(Top: 4f, End: 4f); // In the corner at the end, which is the right in English and the left in Arabic.
/// </code>
/// </example>
public readonly record struct PositionOffsets(float? Start = null, float? Top = null, float? End = null, float? Bottom = null);
