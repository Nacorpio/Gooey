namespace Gooey.Rendering;

/// <summary>One entry of a frame's text draw list: shaped glyphs of one Text in one font face, size and color.</summary>
/// <remarks>
/// <para>
/// A Text whose font has all its characters is one run. One that fallback fonts draw part of is a run for each stretch
/// of one face, with adjacent glyphs, the same <paramref name="QuadIndex"/> and baseline, and left to right.
/// </para>
/// <para>
/// A run of a color font (see <see cref="FontFace.HasColorGlyphs"/>) may hold both color glyphs and plain ones. A backend
/// draws a color glyph in its own colors, faded by the opacity of <paramref name="Color"/>, and tints only the plain ones.
/// </para>
/// </remarks>
/// <param name="Face">The font face the glyphs index into.</param>
/// <param name="Size">The em size, in physical pixels.</param>
/// <param name="Color">The text color of the plain glyphs, blended over what is below it in linear light.</param>
/// <param name="QuadIndex">The number of quads of the draw list drawn before the run, which keeps Elements back to front.</param>
/// <param name="Start">The index of the run's first glyph in <see cref="FramePacket.Glyphs"/>.</param>
/// <param name="Count">The number of glyphs.</param>
/// <param name="Bounds">The pixels the glyphs may paint, by which a backend may skip the run.</param>
public readonly record struct GlyphRun(FontFace Face, float Size, Color Color, int QuadIndex, int Start, int Count, PixelRect Bounds);
