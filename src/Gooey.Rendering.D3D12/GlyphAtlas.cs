using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>
/// The coverage of every glyph drawn so far, rasterized by DirectWrite on first use and packed in rows into one
/// 8-bit texture (ADR-0002).
/// </summary>
/// <remarks>
/// <para>
/// Each glyph is rasterized at <see cref="SubpixelBins"/> horizontal offsets within a pixel, as Skia does, so glyphs are
/// drawn at quarter-pixel positions while every quad still covers whole pixels. Glyphs are rasterized by glyph index,
/// the same index HarfBuzz shapes to, with grayscale antialiasing in the natural rendering mode, which fits horizontal
/// stems to whole pixels as Skia does on Windows.
/// </para>
/// <para>
/// The atlas writes straight into memory the caller maps, usually an upload buffer, and only ever into pixels it has
/// not used before, so a copy the GPU is still making of earlier rows never sees them change. The rows written since
/// the last <see cref="ClearDirtyRows"/> are the ones to upload.
/// </para>
/// </remarks>
internal sealed unsafe class GlyphAtlas : IDisposable
{
    /// <summary>The width and height of the atlas, in pixels.</summary>
    public const int Size = 2048;

    /// <summary>The number of horizontal positions within a pixel that each glyph is rasterized at.</summary>
    public const int SubpixelBins = 4;

    /// <summary>The empty pixels kept around each glyph, so glyphs never bleed into each other.</summary>
    private const int Padding = 1;

    /// <summary>The DirectWrite factory that rasterizes glyphs.</summary>
    private readonly IDWriteFactory2* _factory;

    /// <summary>The pixels of the atlas, <see cref="Size"/> bytes per row.</summary>
    private readonly byte* _pixels;

    /// <summary>The DirectWrite font face of each font face drawn so far.</summary>
    private readonly Dictionary<FontFace, nint> _faces = [];

    /// <summary>Every glyph rasterized so far, including the ones with no pixels.</summary>
    private readonly Dictionary<GlyphKey, AtlasGlyph> _glyphs = [];

    /// <summary>The buffer DirectWrite rasterizes one glyph into, tightly packed.</summary>
    private byte[] _scratch = new byte[64 * 64];

    /// <summary>The left of the next glyph in the current row.</summary>
    private int _penX = Padding;

    /// <summary>The top of the current row.</summary>
    private int _penY = Padding;

    /// <summary>The height of the tallest glyph in the current row.</summary>
    private int _rowHeight;

    /// <summary>Creates an empty atlas over memory the caller has mapped and cleared.</summary>
    /// <param name="pixels">The pixels, <see cref="Size"/> rows of <see cref="Size"/> bytes, all zero.</param>
    /// <exception cref="System.Runtime.InteropServices.COMException">DirectWrite failed.</exception>
    public GlyphAtlas(byte* pixels)
    {
        IDWriteFactory2* factory;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        _factory = factory;
        _pixels = pixels;
    }

    /// <summary>Gets the first row written since the last <see cref="ClearDirtyRows"/>.</summary>
    public int DirtyTop { get; private set; } = int.MaxValue;

    /// <summary>Gets the row after the last row written since the last <see cref="ClearDirtyRows"/>.</summary>
    public int DirtyBottom { get; private set; }

    /// <summary>Gets whether any row was written since the last <see cref="ClearDirtyRows"/>.</summary>
    public bool HasDirtyRows => DirtyBottom > DirtyTop;

    /// <summary>Gets a glyph, rasterizing it into the atlas on first use.</summary>
    /// <param name="face">The font face.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="bin">The horizontal offset within the pixel, in steps of one <see cref="SubpixelBins"/>th of a pixel.</param>
    /// <returns>The glyph's place in the atlas, with a width of <c>0</c> when it has no pixels, such as a space.</returns>
    /// <exception cref="InvalidOperationException">The atlas has no room left for the glyph.</exception>
    public AtlasGlyph Get(FontFace face, float size, ushort glyph, int bin)
    {
        var key = new GlyphKey(face, size, glyph, (byte)bin);
        if (_glyphs.TryGetValue(key, out var entry))
            return entry;

        entry = Rasterize(GetFace(face), size, glyph, bin);
        _glyphs.Add(key, entry);

        return entry;
    }

    /// <summary>Forgets which rows were written, once they are uploaded.</summary>
    public void ClearDirtyRows()
    {
        DirtyTop = int.MaxValue;
        DirtyBottom = 0;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var face in _faces.Values)
            ((IDWriteFontFace*)face)->Release();

        _factory->Release();
    }

    /// <summary>Gets the DirectWrite font face of a font face, opening its file on first use.</summary>
    /// <param name="face">The font face.</param>
    /// <returns>The DirectWrite font face.</returns>
    private IDWriteFontFace* GetFace(FontFace face)
    {
        if (_faces.TryGetValue(face, out var existing))
            return (IDWriteFontFace*)existing;

        IDWriteFontFile* file;
        fixed (char* path = face.File.Path)
            Direct3D12Surface.ThrowIfFailed(_factory->CreateFontFileReference(path, null, &file));

        try
        {
            BOOL isSupported;
            DWRITE_FONT_FILE_TYPE fileType;
            DWRITE_FONT_FACE_TYPE faceType;
            uint faceCount;
            Direct3D12Surface.ThrowIfFailed(file->Analyze(&isSupported, &fileType, &faceType, &faceCount));
            if (!isSupported)
                throw new NotSupportedException($"DirectWrite cannot rasterize the font file {face.File.Path}.");

            IDWriteFontFace* fontFace;
            Direct3D12Surface.ThrowIfFailed(_factory->CreateFontFace(faceType, 1, &file, (uint)face.File.FaceIndex,
                DWRITE_FONT_SIMULATIONS.DWRITE_FONT_SIMULATIONS_NONE, &fontFace));
            _faces.Add(face, (nint)fontFace);

            return fontFace;
        }
        finally
        {
            file->Release();
        }
    }

    /// <summary>Rasterizes one glyph with grayscale antialiasing and packs it into the atlas.</summary>
    /// <param name="face">The DirectWrite font face.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="bin">The horizontal offset within the pixel, in steps of one <see cref="SubpixelBins"/>th of a pixel.</param>
    /// <returns>The glyph's place in the atlas.</returns>
    /// <exception cref="InvalidOperationException">The atlas has no room left for the glyph.</exception>
    private AtlasGlyph Rasterize(IDWriteFontFace* face, float size, ushort glyph, int bin)
    {
        var advance = 0f;
        var run = new DWRITE_GLYPH_RUN
        {
            fontFace = face,
            fontEmSize = size,
            glyphCount = 1,
            glyphIndices = &glyph,
            glyphAdvances = &advance,
        };
        IDWriteGlyphRunAnalysis* analysis;
        Direct3D12Surface.ThrowIfFailed(_factory->CreateGlyphRunAnalysis(&run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL,
            DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DEFAULT,
            DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, (float)bin / SubpixelBins, 0f, &analysis));

        try
        {
            // With grayscale antialiasing, the 1x1 texture holds one byte of coverage per pixel.
            RECT bounds;
            Direct3D12Surface.ThrowIfFailed(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds));
            var width = bounds.right - bounds.left;
            var height = bounds.bottom - bounds.top;
            if (width <= 0 || height <= 0)
                return default;

            if (_scratch.Length < width * height)
                _scratch = new byte[width * height];

            fixed (byte* scratch = _scratch)
                Direct3D12Surface.ThrowIfFailed(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds, scratch, (uint)(width * height)));

            var (x, y) = Allocate(width, height);
            for (var row = 0; row < height; row++)
                _scratch.AsSpan(row * width, width).CopyTo(new Span<byte>(_pixels + ((y + row) * Size) + x, width));

            DirtyTop = Math.Min(DirtyTop, y);
            DirtyBottom = Math.Max(DirtyBottom, y + height);

            return new AtlasGlyph((short)x, (short)y, (short)width, (short)height, (short)bounds.left, (short)bounds.top);
        }
        finally
        {
            analysis->Release();
        }
    }

    /// <summary>Finds room for a glyph in the current row, or starts a new row.</summary>
    /// <param name="width">The glyph's width, in pixels.</param>
    /// <param name="height">The glyph's height, in pixels.</param>
    /// <returns>The top-left corner of the room.</returns>
    /// <exception cref="InvalidOperationException">The atlas has no room left for the glyph.</exception>
    private (int X, int Y) Allocate(int width, int height)
    {
        if (_penX + width + Padding > Size)
        {
            _penX = Padding;
            _penY += _rowHeight + Padding;
            _rowHeight = 0;
        }

        if (_penY + height + Padding > Size || width + (2 * Padding) > Size)
            throw new InvalidOperationException($"The {Size} by {Size} glyph atlas is full.");

        var position = (_penX, _penY);
        _penX += width + Padding;
        _rowHeight = Math.Max(_rowHeight, height);

        return position;
    }

    /// <summary>Identifies one rasterized glyph image.</summary>
    /// <param name="Face">The font face.</param>
    /// <param name="Size">The em size, in physical pixels.</param>
    /// <param name="Glyph">The glyph index.</param>
    /// <param name="Bin">The horizontal offset within the pixel, in steps of one <see cref="SubpixelBins"/>th of a pixel.</param>
    private readonly record struct GlyphKey(FontFace Face, float Size, ushort Glyph, byte Bin);
}

/// <summary>One glyph's place in the <see cref="GlyphAtlas"/>, and where it is drawn relative to its pen position on the baseline.</summary>
/// <param name="X">The left of the glyph in the atlas, in pixels.</param>
/// <param name="Y">The top of the glyph in the atlas, in pixels.</param>
/// <param name="Width">The width, in pixels, which is <c>0</c> for a glyph with no pixels.</param>
/// <param name="Height">The height, in pixels.</param>
/// <param name="Left">The distance from the pen position to the left of the glyph, in pixels.</param>
/// <param name="Top">The distance from the baseline to the top of the glyph, in pixels, which is negative above it.</param>
internal readonly record struct AtlasGlyph(short X, short Y, short Width, short Height, short Left, short Top);
