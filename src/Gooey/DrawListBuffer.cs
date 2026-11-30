using Gooey.Rendering;

namespace Gooey;

/// <summary>The arrays one frame's draw list is written into, reused from frame to frame so frames allocate nothing.</summary>
/// <remarks>
/// <para>
/// Growing replaces an array instead of resizing it in place, so a render thread still drawing a packet that points
/// into the old array keeps reading it unchanged.
/// </para>
/// </remarks>
internal sealed class DrawListBuffer
{
    /// <summary>Gets the quads.</summary>
    public Quad[] Quads { get; private set; } = [];

    /// <summary>Gets the Glyph Runs.</summary>
    public GlyphRun[] GlyphRuns { get; private set; } = [];

    /// <summary>Gets the glyphs of every Glyph Run.</summary>
    public Glyph[] Glyphs { get; private set; } = [];

    /// <summary>Grows the arrays to hold a draw list, doubling each array that is too short.</summary>
    /// <param name="quads">The number of quads.</param>
    /// <param name="glyphRuns">The number of Glyph Runs.</param>
    /// <param name="glyphs">The number of glyphs.</param>
    public void Reserve(int quads, int glyphRuns, int glyphs)
    {
        if (Quads.Length < quads)
            Quads = new Quad[Math.Max(quads, Quads.Length * 2)];

        if (GlyphRuns.Length < glyphRuns)
            GlyphRuns = new GlyphRun[Math.Max(glyphRuns, GlyphRuns.Length * 2)];

        if (Glyphs.Length < glyphs)
            Glyphs = new Glyph[Math.Max(glyphs, Glyphs.Length * 2)];
    }
}
