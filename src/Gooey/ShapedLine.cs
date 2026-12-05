namespace Gooey;

/// <summary>What <see cref="TextShaper"/> measured of one shaped stretch of a line, in physical pixels.</summary>
/// <param name="GlyphCount">The number of glyphs.</param>
/// <param name="RunCount">The number of <see cref="FaceRun"/>s, at least one.</param>
/// <param name="Advance">The width.</param>
/// <param name="Ink">A rectangle that holds the ink, from the pen position and baseline of zero; empty when nothing has ink.</param>
/// <param name="Ascent">The distance from the top of the line to the baseline.</param>
/// <param name="Height">The height, from the tallest ascender to the deepest descender of the fonts of the line.</param>
internal readonly record struct ShapedLine(int GlyphCount, int RunCount, float Advance, Rect Ink, float Ascent, float Height);
