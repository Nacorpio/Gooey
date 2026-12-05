namespace Gooey.Rendering;

/// <summary>One row of glyphs in a full page of a Glyph Atlas, as an <see cref="IGlyphEvictionStrategy"/> sees it.</summary>
/// <param name="Height">The height of the row, in pixels.</param>
/// <param name="Age">
/// The number of draw passes since a glyph of the row was last drawn, which is <c>0</c> for a row the pass being
/// prepared draws from, and <see cref="long.MaxValue"/> for a row that holds no glyph. A frame that draws text is one
/// pass, unless it needs more glyphs than the atlas holds.
/// </param>
public readonly record struct GlyphAtlasRow(int Height, long Age)
{
    /// <summary>Gets whether the pass being prepared draws from the row, which must therefore keep its glyphs.</summary>
    public bool IsInUse => Age == 0;
}
