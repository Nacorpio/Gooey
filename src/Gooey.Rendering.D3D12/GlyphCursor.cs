namespace Gooey.Rendering.D3D12;

/// <summary>Where a draw pass of the <see cref="GlyphRenderer"/> begins among the Glyph Runs of a frame.</summary>
/// <param name="Run">The index of the first run not prepared whole.</param>
/// <param name="Glyph">The index, within that run, of the first glyph not prepared.</param>
/// <param name="Instances">The number of glyph quads the passes before wrote.</param>
internal readonly record struct GlyphCursor(int Run, int Glyph, int Instances);
