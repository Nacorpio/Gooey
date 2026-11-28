using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace ChatListSpike.A;

/// <summary>PROTOTYPE. One glyph's place in the atlas and its offset from the pen position, in pixels.</summary>
public struct AtlasGlyph
{
    public short X;
    public short Y;
    public short Width;
    public short Height;
    public short Left;
    public short Top;
    public bool Ready;
}

/// <summary>
/// PROTOTYPE. A 1024 by 1024 coverage atlas filled on first use. GDI rasterizes each glyph by
/// glyph index, which is the same index HarfBuzz returns for a TrueType font.
/// </summary>
public sealed unsafe class GlyphAtlas : IDisposable
{
    public const int Size = 1024;

    public readonly byte[] Pixels = new byte[Size * Size];

    private readonly AtlasGlyph[] _glyphs = new AtlasGlyph[65536];
    private readonly byte[] _scratch = new byte[64 * 1024];
    private readonly HDC _dc;
    private readonly HFONT _font;
    private int _penX = 1;
    private int _penY = 1;
    private int _rowHeight;

    /// <summary>Creates an empty atlas for Segoe UI at <see cref="Scenario.FontSize"/>.</summary>
    public GlyphAtlas()
    {
        _dc = CreateCompatibleDC(HDC.NULL);
        fixed (char* face = "Segoe UI")
            _font = CreateFontW(-(int)Scenario.FontSize, 0, 0, 0, 400, 0, 0, 0, 1, 4, 0, 4, 0, face);
        SelectObject(_dc, (HGDIOBJ)_font);
    }

    /// <summary>Gets or sets whether <see cref="Pixels"/> changed since the last upload.</summary>
    public bool Dirty { get; set; } = true;

    /// <summary>Gets the number of glyphs rasterized so far.</summary>
    public int GlyphCount { get; private set; }

    /// <summary>Gets a glyph, rasterizing it on first use.</summary>
    public ref readonly AtlasGlyph Get(ushort glyph)
    {
        ref var entry = ref _glyphs[glyph];
        if (!entry.Ready)
            Rasterize(glyph, ref entry);
        return ref entry;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        DeleteObject((HGDIOBJ)_font);
        DeleteDC(_dc);
    }

    private void Rasterize(ushort glyph, ref AtlasGlyph entry)
    {
        var matrix = new MAT2();
        matrix.eM11.value = 1;
        matrix.eM22.value = 1;
        GLYPHMETRICS metrics;
        uint size;
        fixed (byte* scratch = _scratch)
            size = GetGlyphOutlineW(_dc, glyph, GGO_GRAY8_BITMAP | GGO_GLYPH_INDEX, &metrics, (uint)_scratch.Length, scratch, &matrix);

        entry.Ready = true;
        GlyphCount++;
        if (size == 0 || size == GDI_ERROR)
            return;

        var width = (int)metrics.gmBlackBoxX;
        var height = (int)metrics.gmBlackBoxY;
        var pitch = (width + 3) & ~3;
        if (_penX + width + 1 > Size)
        {
            _penX = 1;
            _penY += _rowHeight + 1;
            _rowHeight = 0;
        }

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
                Pixels[(_penY + y) * Size + _penX + x] = (byte)(_scratch[y * pitch + x] * 255 / 64);
        }

        entry.X = (short)_penX;
        entry.Y = (short)_penY;
        entry.Width = (short)width;
        entry.Height = (short)height;
        entry.Left = (short)metrics.gmptGlyphOrigin.x;
        entry.Top = (short)metrics.gmptGlyphOrigin.y;
        _penX += width + 1;
        _rowHeight = Math.Max(_rowHeight, height);
        Dirty = true;
    }
}
