namespace Gooey.Rendering;

/// <summary>One shaped glyph of a <see cref="GlyphRun"/>: a glyph of the run's font face, placed on the baseline.</summary>
/// <param name="Id">The glyph index in the font file, as shaping gives it, which is not a character code.</param>
/// <param name="X">The pen position of the glyph, in physical pixels, with the fraction of a pixel that shaping gives it.</param>
/// <param name="Y">The baseline of the glyph, in physical pixels.</param>
public readonly record struct Glyph(ushort Id, float X, float Y);
