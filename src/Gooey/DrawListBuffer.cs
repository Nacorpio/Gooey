using Gooey.Rendering;

namespace Gooey;

/// <summary>The arrays one frame's draw list and Damage are written into, reused from frame to frame so frames allocate nothing.</summary>
/// <remarks>
/// <para>
/// Growing replaces an array instead of resizing it in place, so a render thread still drawing a packet that points
/// into the old array keeps reading it unchanged.
/// </para>
/// </remarks>
internal sealed partial class DrawListBuffer
{
    /// <summary>Gets the quads.</summary>
    public Quad[] Quads { get; private set; } = [];

    /// <summary>Gets the Glyph Runs.</summary>
    public GlyphRun[] GlyphRuns { get; private set; } = [];

    /// <summary>Gets the glyphs of every Glyph Run.</summary>
    public Glyph[] Glyphs { get; private set; } = [];

    /// <summary>Gets the clips the entries of the draw list name, at the start of an array that may be longer.</summary>
    public ClipRegion[] Clips { get; private set; } = [];

    /// <summary>Makes room for a number of clips, with the one that means none.</summary>
    /// <param name="clips">The number of Elements that clip.</param>
    public void ReserveClips(int clips)
    {
        if (Clips.Length < clips + 1)
            Clips = new ClipRegion[Math.Max(clips + 1, Clips.Length * 2)];
    }

    /// <summary>Gets the damaged regions, at the start of an array that may be longer.</summary>
    public PixelRect[] Damage { get; private set; } = [];

    /// <summary>Makes room for a number of damaged regions, so copying that many allocates nothing.</summary>
    /// <param name="regions">The number of regions.</param>
    public void ReserveDamage(int regions)
    {
        if (Damage.Length < regions)
            Damage = new PixelRect[regions];
    }

    /// <summary>Copies the damaged regions of a frame, growing the array when it is too short.</summary>
    /// <param name="regions">The regions.</param>
    /// <returns>The copy.</returns>
    public ReadOnlyMemory<PixelRect> CopyDamage(ReadOnlySpan<PixelRect> regions)
    {
        ReserveDamage(regions.Length);
        regions.CopyTo(Damage);

        return new ReadOnlyMemory<PixelRect>(Damage, 0, regions.Length);
    }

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
