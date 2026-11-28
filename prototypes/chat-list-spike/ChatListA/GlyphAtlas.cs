using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static ChatListSpike.GpuWindow;
using static TerraFX.Interop.DirectX.DirectX;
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
/// PROTOTYPE. A 1024 by 1024 coverage atlas filled on first use. DirectWrite rasterizes each glyph by glyph
/// index (the same index HarfBuzz returns) with grayscale antialiasing, at four horizontal subpixel positions,
/// so glyphs can be placed at quarter-pixel precision like Skia's subpixel text.
/// </summary>
public sealed unsafe class GlyphAtlas : IDisposable
{
    public const int Size = 1024;
    public const int SubpixelBins = 4;

    public readonly byte[] Pixels = new byte[Size * Size];

    private readonly AtlasGlyph[] _glyphs = new AtlasGlyph[65536 * SubpixelBins];
    private readonly byte[] _scratch = new byte[64 * 1024];
    private readonly IDWriteFactory2* _factory;
    private readonly IDWriteFontFace* _face;
    private int _penX = 1;
    private int _penY = 1;
    private int _rowHeight;

    /// <summary>Creates an empty atlas for the Scenario font at <see cref="Scenario.FontSize"/>.</summary>
    public GlyphAtlas()
    {
        IDWriteFactory2* factory;
        Check(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        _factory = factory;

        IDWriteFontFile* file;
        fixed (char* path = Shaper.FontPath)
            Check(factory->CreateFontFileReference(path, null, &file));
        IDWriteFontFace* face;
        Check(factory->CreateFontFace(DWRITE_FONT_FACE_TYPE.DWRITE_FONT_FACE_TYPE_TRUETYPE, 1, &file, 0,
            DWRITE_FONT_SIMULATIONS.DWRITE_FONT_SIMULATIONS_NONE, &face));
        file->Release();
        _face = face;
    }

    /// <summary>Gets or sets whether <see cref="Pixels"/> changed since the last upload.</summary>
    public bool Dirty { get; set; } = true;

    /// <summary>Gets the number of glyph images rasterized so far, counting each subpixel position.</summary>
    public int GlyphCount { get; private set; }

    /// <summary>Gets a glyph at one of the <see cref="SubpixelBins"/> horizontal positions, rasterizing it on first use.</summary>
    public ref readonly AtlasGlyph Get(ushort glyph, int bin)
    {
        ref var entry = ref _glyphs[glyph * SubpixelBins + bin];
        if (!entry.Ready)
            Rasterize(glyph, bin, ref entry);
        return ref entry;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _face->Release();
        _factory->Release();
    }

    private void Rasterize(ushort glyph, int bin, ref AtlasGlyph entry)
    {
        entry.Ready = true;
        GlyphCount++;

        var advance = 0f;
        var run = new DWRITE_GLYPH_RUN
        {
            fontFace = _face,
            fontEmSize = Scenario.FontSize,
            glyphCount = 1,
            glyphIndices = &glyph,
            glyphAdvances = &advance,
        };
        IDWriteGlyphRunAnalysis* analysis;
        Check(_factory->CreateGlyphRunAnalysis(&run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL_SYMMETRIC,
            DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DEFAULT,
            DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, (float)bin / SubpixelBins, 0, &analysis));

        RECT bounds;
        Check(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds));
        var width = bounds.right - bounds.left;
        var height = bounds.bottom - bounds.top;
        if (width <= 0 || height <= 0)
        {
            analysis->Release();
            return;
        }

        fixed (byte* scratch = _scratch)
            Check(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds, scratch, (uint)_scratch.Length));
        analysis->Release();

        if (_penX + width + 1 > Size)
        {
            _penX = 1;
            _penY += _rowHeight + 1;
            _rowHeight = 0;
        }

        for (var y = 0; y < height; y++)
            _scratch.AsSpan(y * width, width).CopyTo(Pixels.AsSpan((_penY + y) * Size + _penX, width));

        entry.X = (short)_penX;
        entry.Y = (short)_penY;
        entry.Width = (short)width;
        entry.Height = (short)height;
        entry.Left = (short)bounds.left;
        entry.Top = (short)bounds.top;
        _penX += width + 1;
        _rowHeight = Math.Max(_rowHeight, height);
        Dirty = true;
    }
}
