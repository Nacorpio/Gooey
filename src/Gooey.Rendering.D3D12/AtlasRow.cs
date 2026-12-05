namespace Gooey.Rendering.D3D12;

/// <summary>One row of an <see cref="AtlasPage"/>: a strip across the page that holds glyphs side by side, or empty room.</summary>
/// <param name="top">The first line of the row in the page.</param>
/// <param name="height">The height, in pixels.</param>
internal sealed class AtlasRow(int top, int height)
{
    /// <summary>Gets the first line of the row in the page.</summary>
    public int Top { get; } = top;

    /// <summary>Gets the height, in pixels.</summary>
    public int Height { get; } = height;

    /// <summary>Gets or sets the left of the next glyph of the row. The default is <c>0</c>, for an empty row.</summary>
    public int PenX { get; set; }

    /// <summary>Gets or sets the number of glyph pictures in the row. The default is <c>0</c>.</summary>
    public int Glyphs { get; set; }

    /// <summary>Gets or sets the number of the last draw pass that drew a glyph of the row. The default is <c>0</c>.</summary>
    public long LastPass { get; set; }

    /// <summary>Gets or sets the left of the part written since the last upload. The default is <see cref="int.MaxValue"/>, for none.</summary>
    public int DirtyLeft { get; set; } = int.MaxValue;

    /// <summary>Gets the keys the atlas finds the glyphs of the row by, which leave with them.</summary>
    public List<GlyphKey> Keys { get; } = [];
}
