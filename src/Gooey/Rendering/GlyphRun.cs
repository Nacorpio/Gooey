namespace Gooey.Rendering;

/// <summary>One entry of a frame's text draw list: the shaped glyphs of one Text, in one font face, size and color.</summary>
/// <param name="Face">The font face the glyphs index into.</param>
/// <param name="Size">The em size, in physical pixels.</param>
/// <param name="Color">The text color, blended over what is below it in linear light.</param>
/// <param name="QuadIndex">The number of quads of the draw list drawn before the run, which keeps Elements back to front.</param>
/// <param name="Start">The index of the run's first glyph in <see cref="FramePacket.Glyphs"/>.</param>
/// <param name="Count">The number of glyphs.</param>
/// <param name="Bounds">The pixels the glyphs may paint, by which a backend may skip the run.</param>
public readonly record struct GlyphRun(FontFace Face, float Size, Color Color, int QuadIndex, int Start, int Count, PixelRect Bounds);
