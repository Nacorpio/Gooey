using System.Runtime.InteropServices;

namespace Gooey.Rendering.D3D12;

/// <summary>One square page of the <see cref="GlyphAtlas"/>: its pixels, and the rows its glyphs are packed in.</summary>
/// <remarks>
/// <para>
/// The rows cover the page from the top, each as high as the glyphs it was made for. A row keeps its glyphs until it is
/// evicted whole, together with adjacent rows when a taller glyph needs their room.
/// </para>
/// <para>
/// The pixels are the CPU's own. <see cref="DirtyRows"/> names the parts written since the last <see cref="ClearDirty"/>,
/// which are the ones to copy to the texture of the page.
/// </para>
/// </remarks>
internal sealed unsafe class AtlasPage : IDisposable
{
    /// <summary>The empty pixels kept around each glyph, so glyphs never bleed into each other.</summary>
    private const int Padding = 1;

    /// <summary>The height of every new row is a multiple of this, so glyphs of nearly one height share rows.</summary>
    private const int RowStep = 4;

    /// <summary>The rows, from the top, which together cover the page below the padding.</summary>
    private readonly List<AtlasRow> _rows = [];

    /// <summary>The rows written since the last <see cref="ClearDirty"/>.</summary>
    private readonly List<AtlasRow> _dirtyRows = [];

    /// <summary>The rows as an eviction strategy sees them, reused from selection to selection.</summary>
    private GlyphAtlasRow[] _view = [];

    /// <summary>The pixels.</summary>
    private byte* _pixels;

    /// <summary>Creates an empty page.</summary>
    /// <param name="size">The width and height, in pixels.</param>
    /// <param name="bytesPerPixel">The bytes of one pixel: <c>1</c> for coverage and <c>4</c> for color.</param>
    public AtlasPage(int size, int bytesPerPixel)
    {
        Size = size;
        BytesPerPixel = bytesPerPixel;
        _pixels = (byte*)NativeMemory.AllocZeroed((nuint)size * (nuint)size * (nuint)bytesPerPixel);
        _rows.Add(new AtlasRow(Padding, size - Padding));
    }

    /// <summary>Gets the width and height of the page, in pixels.</summary>
    public int Size { get; }

    /// <summary>Gets the bytes of one pixel.</summary>
    public int BytesPerPixel { get; }

    /// <summary>Gets the pixels, <see cref="Size"/> rows of <see cref="Size"/> pixels.</summary>
    public byte* Pixels => _pixels;

    /// <summary>Gets the rows written since the last <see cref="ClearDirty"/>.</summary>
    public ReadOnlySpan<AtlasRow> DirtyRows => CollectionsMarshal.AsSpan(_dirtyRows);

    /// <summary>Gets whether a glyph is small enough to fit an empty page.</summary>
    /// <param name="width">The glyph's width, in pixels.</param>
    /// <param name="height">The glyph's height, in pixels.</param>
    /// <returns><see langword="true"/> when an empty page has room for it.</returns>
    public bool CanHold(int width, int height) => width + (2 * Padding) <= Size && height + (2 * Padding) <= Size;

    /// <summary>Copies a glyph into a row with room for it, or into a new row in room no glyph holds. Nothing is evicted.</summary>
    /// <param name="source">The pixels of the glyph, tightly packed.</param>
    /// <param name="width">The glyph's width, in pixels.</param>
    /// <param name="height">The glyph's height, in pixels.</param>
    /// <param name="x">The left of the glyph in the page.</param>
    /// <param name="y">The top of the glyph in the page.</param>
    /// <returns>The row that holds the glyph, or <see langword="null"/> when the page has no room for it.</returns>
    public AtlasRow? TryAdd(ReadOnlySpan<byte> source, int width, int height, out int x, out int y)
    {
        x = 0;
        y = 0;
        if (!CanHold(width, height))
            return null;

        var need = height + Padding;
        var rounded = (need + RowStep - 1) / RowStep * RowStep;

        // A row not much taller than the glyph comes first, then a new row, and only then the room above a short glyph.
        var row = FindRow(width, need, rounded + Math.Max(RowStep, need / 4)) ?? AddRow(need, rounded) ?? FindRow(width, need, Size);
        if (row is null)
            return null;

        x = row.PenX;
        y = row.Top;
        row.PenX += width + Padding;
        row.Glyphs++;
        if (row.DirtyLeft == int.MaxValue)
            _dirtyRows.Add(row);

        row.DirtyLeft = Math.Min(row.DirtyLeft, x);

        var rowBytes = width * BytesPerPixel;
        for (var line = 0; line < height; line++)
            source.Slice(line * rowBytes, rowBytes).CopyTo(new Span<byte>(_pixels + ((((y + line) * (long)Size) + x) * BytesPerPixel), rowBytes));

        return row;
    }

    /// <summary>Asks a strategy which adjacent rows to evict for a glyph.</summary>
    /// <param name="strategy">The strategy.</param>
    /// <param name="height">The glyph's height, in pixels, which an empty page has room for.</param>
    /// <param name="pass">The number of the draw pass being prepared.</param>
    /// <param name="selection">The rows picked.</param>
    /// <returns><see langword="false"/> when the strategy picked nothing.</returns>
    /// <exception cref="InvalidOperationException">The strategy picked rows that are in use, that are not tall enough or that the page has none of.</exception>
    public bool TrySelect(IGlyphEvictionStrategy strategy, int height, long pass, out AtlasSelection selection)
    {
        selection = default;
        var need = height + Padding;
        var view = View(pass);
        if (!strategy.TrySelectRows(view, need, out var first, out var count))
            return false;

        if (first < 0 || count <= 0 || first > view.Length - count)
            throw new InvalidOperationException($"{strategy.GetType().Name} picked {count} rows from index {first} of a page with {view.Length} rows.");

        var total = 0;
        var age = long.MaxValue;
        foreach (var row in view.Slice(first, count))
        {
            if (row.IsInUse)
                throw new InvalidOperationException($"{strategy.GetType().Name} picked a row that the pass being prepared draws from.");

            total += row.Height;
            age = Math.Min(age, row.Age);
        }

        if (total < need)
            throw new InvalidOperationException($"{strategy.GetType().Name} picked rows {total} pixels high for a glyph that needs {need}.");

        selection = new AtlasSelection(first, count, age);

        return true;
    }

    /// <summary>Gets whether the pass being prepared draws from any row.</summary>
    /// <param name="pass">The number of the pass.</param>
    /// <returns><see langword="true"/> when a row is in use.</returns>
    public bool IsDrawnFrom(long pass)
    {
        foreach (var row in _rows)
        {
            if (row.Glyphs > 0 && row.LastPass == pass)
                return true;
        }

        return false;
    }

    /// <summary>Gets a row.</summary>
    /// <param name="index">The index of the row, from the top.</param>
    /// <returns>The row.</returns>
    public AtlasRow GetRow(int index) => _rows[index];

    /// <summary>Takes adjacent rows out of the page, leaving their room, and that of empty rows beside them, as one empty row.</summary>
    /// <param name="first">The index of the first row.</param>
    /// <param name="count">The number of rows.</param>
    public void Clear(int first, int count)
    {
        if (first > 0 && _rows[first - 1].Glyphs == 0)
        {
            first--;
            count++;
        }

        if (first + count < _rows.Count && _rows[first + count].Glyphs == 0)
            count++;

        var top = _rows[first].Top;
        var last = _rows[first + count - 1];
        var empty = new AtlasRow(top, last.Top + last.Height - top);
        _rows.RemoveRange(first, count);
        _rows.Insert(first, empty);
    }

    /// <summary>Forgets which parts were written, once they are copied to the texture.</summary>
    public void ClearDirty()
    {
        foreach (var row in _dirtyRows)
            row.DirtyLeft = int.MaxValue;

        _dirtyRows.Clear();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        NativeMemory.Free(_pixels);
        _pixels = null;
    }

    /// <summary>Finds the lowest row that holds glyphs, is tall enough and has room at its end.</summary>
    /// <param name="width">The glyph's width, in pixels.</param>
    /// <param name="need">The height the row needs, in pixels.</param>
    /// <param name="tallest">The height the row may have at most, in pixels.</param>
    /// <returns>The row, or <see langword="null"/> when there is none.</returns>
    private AtlasRow? FindRow(int width, int need, int tallest)
    {
        AtlasRow? best = null;
        foreach (var row in _rows)
        {
            if (row.Glyphs > 0 && row.Height >= need && row.Height <= tallest && row.PenX + width + Padding <= Size && (best is null || row.Height < best.Height))
                best = row;
        }

        return best;
    }

    /// <summary>Makes a new row at the top of the lowest empty row that is tall enough.</summary>
    /// <param name="need">The height the row needs, in pixels.</param>
    /// <param name="rounded">The height the row gets when the empty room allows, in pixels.</param>
    /// <returns>The new row, with no glyph yet, or <see langword="null"/> when no empty row is tall enough.</returns>
    private AtlasRow? AddRow(int need, int rounded)
    {
        var index = -1;
        for (var i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Glyphs == 0 && _rows[i].Height >= need && (index < 0 || _rows[i].Height < _rows[index].Height))
                index = i;
        }

        if (index < 0)
            return null;

        var empty = _rows[index];
        var row = new AtlasRow(empty.Top, Math.Min(rounded, empty.Height)) { PenX = Padding };
        _rows[index] = row;
        if (empty.Height > row.Height)
            _rows.Insert(index + 1, new AtlasRow(row.Top + row.Height, empty.Height - row.Height));

        // The room may hold pixels of evicted glyphs, which must not show up around the new ones.
        new Span<byte>(_pixels + ((long)row.Top * Size * BytesPerPixel), row.Height * Size * BytesPerPixel).Clear();

        return row;
    }

    /// <summary>Lists the rows as an eviction strategy sees them.</summary>
    /// <param name="pass">The number of the draw pass being prepared.</param>
    /// <returns>The rows, valid until the next call.</returns>
    private ReadOnlySpan<GlyphAtlasRow> View(long pass)
    {
        if (_view.Length < _rows.Count)
            _view = new GlyphAtlasRow[Math.Max(_rows.Count, _view.Length * 2)];

        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            _view[i] = new GlyphAtlasRow(row.Height, row.Glyphs == 0 ? long.MaxValue : pass - row.LastPass);
        }

        return _view.AsSpan(0, _rows.Count);
    }
}
