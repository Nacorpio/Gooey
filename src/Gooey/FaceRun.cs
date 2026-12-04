using Gooey.Rendering;

namespace Gooey;

/// <summary>Adjacent shaped glyphs of a Text that index into one font face, which are drawn as one Glyph Run.</summary>
/// <param name="Face">The font face.</param>
/// <param name="Count">The number of glyphs.</param>
internal readonly record struct FaceRun(FontFace Face, int Count);
