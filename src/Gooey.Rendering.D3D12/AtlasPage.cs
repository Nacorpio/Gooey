namespace Gooey.Rendering.D3D12;

/// <summary>One square page of the <see cref="GlyphAtlas"/>, packed in rows, over memory the caller has mapped and cleared.</summary>
/// <remarks>
/// <para>
/// Glyphs are only ever written into pixels the page has not used before, so a copy the GPU is still making of earlier
/// rows never sees them change. The rows written since the last <see cref="ClearDirtyRows"/> are the ones to upload.
/// </para>
/// </remarks>
/// <param name="pixels">The pixels, <paramref name="size"/> rows of <paramref name="size"/> pixels, all zero.</param>
/// <param name="size">The width and height, in pixels.</param>
/// <param name="bytesPerPixel">The bytes of one pixel: <c>1</c> for coverage and <c>4</c> for color.</param>
internal sealed unsafe class AtlasPage(byte* pixels, int size, int bytesPerPixel)
{
    /// <summary>The empty pixels kept around each glyph, so glyphs never bleed into each other.</summary>
    private const int Padding = 1;

    /// <summary>The pixels.</summary>
    private readonly byte* _pixels = pixels;

    /// <summary>The left of the next glyph in the current row.</summary>
    private int _penX = Padding;

    /// <summary>The top of the current row.</summary>
    private int _penY = Padding;

    /// <summary>The height of the tallest glyph in the current row.</summary>
    private int _rowHeight;

    /// <summary>Gets the width and height of the page, in pixels.</summary>
    public int Size { get; } = size;

    /// <summary>Gets the bytes of one pixel.</summary>
    public int BytesPerPixel { get; } = bytesPerPixel;

    /// <summary>Gets the first row written since the last <see cref="ClearDirtyRows"/>.</summary>
    public int DirtyTop { get; private set; } = int.MaxValue;

    /// <summary>Gets the row after the last row written since the last <see cref="ClearDirtyRows"/>.</summary>
    public int DirtyBottom { get; private set; }

    /// <summary>Gets whether any row was written since the last <see cref="ClearDirtyRows"/>.</summary>
    public bool HasDirtyRows => DirtyBottom > DirtyTop;

    /// <summary>Gets whether a glyph is small enough to fit an empty page.</summary>
    /// <param name="width">The glyph's width, in pixels.</param>
    /// <param name="height">The glyph's height, in pixels.</param>
    /// <returns><see langword="true"/> when an empty page has room for it.</returns>
    public bool CanHold(int width, int height) => width + (2 * Padding) <= Size && height + (2 * Padding) <= Size;

    /// <summary>Copies a glyph into the current row, or into a new row.</summary>
    /// <param name="source">The pixels of the glyph, tightly packed.</param>
    /// <param name="width">The glyph's width, in pixels.</param>
    /// <param name="height">The glyph's height, in pixels.</param>
    /// <param name="x">The left of the glyph in the page.</param>
    /// <param name="y">The top of the glyph in the page.</param>
    /// <returns><see langword="false"/> when the page has no room left for the glyph.</returns>
    public bool TryAdd(ReadOnlySpan<byte> source, int width, int height, out int x, out int y)
    {
        x = 0;
        y = 0;
        if (!CanHold(width, height))
            return false;

        var wraps = _penX + width + Padding > Size;
        var top = wraps ? _penY + _rowHeight + Padding : _penY;
        if (top + height + Padding > Size)
            return false;

        if (wraps)
        {
            _penX = Padding;
            _penY = top;
            _rowHeight = 0;
        }

        x = _penX;
        y = _penY;
        _penX += width + Padding;
        _rowHeight = Math.Max(_rowHeight, height);

        var rowBytes = width * BytesPerPixel;
        for (var row = 0; row < height; row++)
            source.Slice(row * rowBytes, rowBytes).CopyTo(new Span<byte>(_pixels + ((((y + row) * Size) + x) * (long)BytesPerPixel), rowBytes));

        DirtyTop = Math.Min(DirtyTop, y);
        DirtyBottom = Math.Max(DirtyBottom, y + height);

        return true;
    }

    /// <summary>Forgets which rows were written, once they are uploaded.</summary>
    public void ClearDirtyRows()
    {
        DirtyTop = int.MaxValue;
        DirtyBottom = 0;
    }
}
