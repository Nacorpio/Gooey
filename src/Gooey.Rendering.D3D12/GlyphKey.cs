namespace Gooey.Rendering.D3D12;

/// <summary>Identifies one rasterized glyph image.</summary>
/// <param name="Face">The font face.</param>
/// <param name="Size">The em size, in physical pixels.</param>
/// <param name="Glyph">The glyph index.</param>
/// <param name="Bin">The horizontal offset within the pixel, in steps of one <see cref="GlyphAtlas.SubpixelBins"/>th of a pixel, or <see cref="GlyphAtlas.ColorBin"/>.</param>
internal readonly record struct GlyphKey(FontFace Face, float Size, ushort Glyph, byte Bin);
