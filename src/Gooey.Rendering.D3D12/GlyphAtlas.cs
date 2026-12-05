using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>
/// Every glyph drawn so far, rasterized by DirectWrite on first use and packed in rows into square pages: the coverage
/// of plain glyphs into one 8-bit page, and color glyphs, such as emoji, into color pages beside it (ADR-0002).
/// </summary>
/// <remarks>
/// <para>
/// Each plain glyph is rasterized at <see cref="SubpixelBins"/> horizontal offsets within a pixel, as Skia does, so glyphs
/// are drawn at quarter-pixel positions while every quad still covers whole pixels. Glyphs are rasterized by glyph index,
/// the same index HarfBuzz shapes to, with grayscale antialiasing in the natural rendering mode, which fits horizontal
/// stems to whole pixels as Skia does on Windows.
/// </para>
/// <para>
/// A color glyph is rasterized once and drawn at the nearest whole pixel, since a picture gains nothing from four copies.
/// Color pages are added when the first color glyph needs one and when the others have no room, so a window with no emoji
/// pays for none. A color glyph too large for a color page, which is over 1,000 pixels across, is drawn as coverage.
/// </para>
/// <para>
/// The atlas writes straight into memory the caller maps, usually an upload buffer, and only ever into pixels it has
/// not used before; see <see cref="AtlasPage"/>.
/// </para>
/// </remarks>
internal sealed unsafe class GlyphAtlas : IDisposable
{
    /// <summary>The width and height of the coverage page, in pixels.</summary>
    public const int Size = 2048;

    /// <summary>The width and height of a color page, in pixels, which takes 4 MiB.</summary>
    public const int ColorSize = 1024;

    /// <summary>The largest number of color pages.</summary>
    public const int MaxColorPages = 4;

    /// <summary>The number of horizontal positions within a pixel that each plain glyph is rasterized at.</summary>
    public const int SubpixelBins = 4;

    /// <summary>The bin a color glyph is kept under, which is none a plain glyph is rasterized at.</summary>
    private const int ColorBin = SubpixelBins;

    /// <summary>The DirectWrite factory that rasterizes glyphs.</summary>
    private readonly IDWriteFactory2* _factory;

    /// <summary>The coverage page.</summary>
    private readonly AtlasPage _coverage;

    /// <summary>The color pages added so far.</summary>
    private readonly List<AtlasPage> _colorPages = [];

    /// <summary>Gets the mapped and cleared memory of a new color page, by its index.</summary>
    private readonly Func<int, nint> _addColorPage;

    /// <summary>Rasterizes color glyphs.</summary>
    private readonly ColorGlyphRasterizer _color = new();

    /// <summary>The DirectWrite font face of each font face drawn so far.</summary>
    private readonly Dictionary<FontFace, Face> _faces = [];

    /// <summary>Every glyph rasterized so far, including the ones with no pixels.</summary>
    private readonly Dictionary<GlyphKey, AtlasGlyph> _glyphs = [];

    /// <summary>The buffer DirectWrite rasterizes one glyph into, tightly packed.</summary>
    private byte[] _scratch = new byte[64 * 64];

    /// <summary>Creates an empty atlas over memory the caller maps and clears.</summary>
    /// <param name="coveragePixels">The coverage page, <see cref="Size"/> rows of <see cref="Size"/> bytes, all zero.</param>
    /// <param name="addColorPage">
    /// Called with the index of each new color page, from <c>0</c>, for its memory: <see cref="ColorSize"/> rows of
    /// <see cref="ColorSize"/> pixels of 4 bytes, all zero.
    /// </param>
    /// <exception cref="System.Runtime.InteropServices.COMException">DirectWrite failed.</exception>
    public GlyphAtlas(byte* coveragePixels, Func<int, nint> addColorPage)
    {
        IDWriteFactory2* factory;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        _factory = factory;
        _coverage = new AtlasPage(coveragePixels, Size, 1);
        _addColorPage = addColorPage;
    }

    /// <summary>Gets the number of pages: the coverage page and the color pages added so far.</summary>
    public int PageCount => 1 + _colorPages.Count;

    /// <summary>Gets a page.</summary>
    /// <param name="index">The index of the page: <c>0</c> for the coverage page, and from <c>1</c> for the color pages.</param>
    /// <returns>The page.</returns>
    public AtlasPage GetPage(int index) => index == 0 ? _coverage : _colorPages[index - 1];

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

        var opened = GetFace(face);
        if (!opened.IsColor || !TryGetColor(opened.Pointer, key, out entry))
            entry = Rasterize(opened.Pointer, size, glyph, bin);

        _glyphs.Add(key, entry);

        return entry;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var face in _faces.Values)
            face.Pointer->Release();

        _factory->Release();
    }

    /// <summary>Gets a color glyph for a position within the pixel, rasterizing its picture into a color page on first use.</summary>
    /// <param name="face">The DirectWrite font face, of a color font.</param>
    /// <param name="key">The glyph and the position asked for.</param>
    /// <param name="entry">The glyph's place in the atlas, moved to the nearest whole pixel.</param>
    /// <returns><see langword="false"/> when the glyph has no colors, or its picture is too large for a color page.</returns>
    /// <exception cref="InvalidOperationException">The atlas has no room left for the glyph.</exception>
    private bool TryGetColor(IDWriteFontFace* face, GlyphKey key, out AtlasGlyph entry)
    {
        var color = key with { Bin = ColorBin };
        if (!_glyphs.TryGetValue(color, out entry))
        {
            if (!_color.TryRasterize(_factory, face, key.Size, key.Glyph, out var bounds, out var pixels))
                return false;

            if (!pixels.IsEmpty)
            {
                var width = bounds.right - bounds.left;
                var height = bounds.bottom - bounds.top;
                if (width > ColorSize - 2 || height > ColorSize - 2)
                    return false;

                var (page, x, y) = AddColor(pixels, width, height);
                entry = new AtlasGlyph((short)x, (short)y, (short)width, (short)height, (short)bounds.left, (short)bounds.top, (byte)page);
            }

            _glyphs.Add(color, entry);
        }

        // The pen position was floored to a whole pixel, so the second half of the pixel rounds up to the next.
        if (key.Bin >= SubpixelBins / 2)
            entry = entry with { Left = (short)(entry.Left + 1) };

        return true;
    }

    /// <summary>Copies a color picture into the first color page with room for it, adding a page when none has.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="width">The width, in pixels, which an empty page has room for.</param>
    /// <param name="height">The height, in pixels, which an empty page has room for.</param>
    /// <returns>The index of the page, from <c>1</c>, and the top-left corner of the picture in it.</returns>
    /// <exception cref="InvalidOperationException">The atlas has no room left for the glyph.</exception>
    private (int Page, int X, int Y) AddColor(ReadOnlySpan<byte> pixels, int width, int height)
    {
        for (var i = 0; i < _colorPages.Count; i++)
        {
            if (_colorPages[i].TryAdd(pixels, width, height, out var left, out var top))
                return (i + 1, left, top);
        }

        if (_colorPages.Count == MaxColorPages)
            throw new InvalidOperationException($"The {MaxColorPages} color pages of the glyph atlas, {ColorSize} by {ColorSize} each, are full.");

        var page = new AtlasPage((byte*)_addColorPage(_colorPages.Count), ColorSize, 4);
        _colorPages.Add(page);
        page.TryAdd(pixels, width, height, out var x, out var y);

        return (_colorPages.Count, x, y);
    }

    /// <summary>Gets the DirectWrite font face of a font face, opening its file on first use.</summary>
    /// <param name="face">The font face.</param>
    /// <returns>The DirectWrite font face.</returns>
    private Face GetFace(FontFace face)
    {
        if (_faces.TryGetValue(face, out var existing))
            return existing;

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
            var opened = new Face(fontFace, IsColorFont(fontFace));
            _faces.Add(face, opened);

            return opened;
        }
        finally
        {
            file->Release();
        }
    }

    /// <summary>Gets whether DirectWrite finds colors in a font face.</summary>
    /// <param name="face">The DirectWrite font face.</param>
    /// <returns><see langword="true"/> for a color font.</returns>
    private static bool IsColorFont(IDWriteFontFace* face)
    {
        IDWriteFontFace2* face2;
        if (face->QueryInterface(__uuidof<IDWriteFontFace2>(), (void**)&face2).FAILED)
            return false;

        bool isColor = face2->IsColorFont();
        face2->Release();

        return isColor;
    }

    /// <summary>Rasterizes one glyph as coverage with grayscale antialiasing and packs it into the coverage page.</summary>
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

            if (!_coverage.TryAdd(_scratch.AsSpan(0, width * height), width, height, out var x, out var y))
                throw new InvalidOperationException($"The {Size} by {Size} glyph atlas is full.");

            return new AtlasGlyph((short)x, (short)y, (short)width, (short)height, (short)bounds.left, (short)bounds.top);
        }
        finally
        {
            analysis->Release();
        }
    }

    /// <summary>Identifies one rasterized glyph image.</summary>
    /// <param name="Face">The font face.</param>
    /// <param name="Size">The em size, in physical pixels.</param>
    /// <param name="Glyph">The glyph index.</param>
    /// <param name="Bin">The horizontal offset within the pixel, in steps of one <see cref="SubpixelBins"/>th of a pixel, or <see cref="ColorBin"/>.</param>
    private readonly record struct GlyphKey(FontFace Face, float Size, ushort Glyph, byte Bin);

    /// <summary>A font face opened in DirectWrite.</summary>
    /// <param name="pointer">The DirectWrite font face.</param>
    /// <param name="isColor">Whether it is a color font.</param>
    private readonly struct Face(IDWriteFontFace* pointer, bool isColor)
    {
        /// <summary>The DirectWrite font face.</summary>
        public readonly IDWriteFontFace* Pointer = pointer;

        /// <summary>Whether it is a color font.</summary>
        public readonly bool IsColor = isColor;
    }
}

/// <summary>One glyph's place in the <see cref="GlyphAtlas"/>, and where it is drawn relative to its pen position on the baseline.</summary>
/// <param name="X">The left of the glyph in the atlas, in pixels.</param>
/// <param name="Y">The top of the glyph in the atlas, in pixels.</param>
/// <param name="Width">The width, in pixels, which is <c>0</c> for a glyph with no pixels.</param>
/// <param name="Height">The height, in pixels.</param>
/// <param name="Left">The distance from the pen position to the left of the glyph, in pixels.</param>
/// <param name="Top">The distance from the baseline to the top of the glyph, in pixels, which is negative above it.</param>
/// <param name="Page">The page that holds it: <c>0</c> for the coverage page, and from <c>1</c> for the color pages.</param>
internal readonly record struct AtlasGlyph(short X, short Y, short Width, short Height, short Left, short Top, byte Page = 0);
