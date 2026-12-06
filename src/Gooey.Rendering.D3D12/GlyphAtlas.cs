using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>
/// The glyphs drawn of late, rasterized by DirectWrite on first use and packed in rows into square pages: the coverage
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
/// pays for none. A color glyph too large for a color page, which is over 1,000 pixels across, is drawn as coverage, and
/// one too large for the coverage page too, which is over 2,000 pixels across, is not drawn.
/// </para>
/// <para>
/// When a glyph finds no room, an <see cref="IGlyphEvictionStrategy"/> picks rows whose glyphs leave. Glyphs are looked
/// up in draw passes, which <see cref="EndPass"/> separates, and a row that the current pass draws from never leaves.
/// When no room can be made, <see cref="TryGet"/> says so, and the caller draws what it has looked up and ends the pass.
/// </para>
/// <para>
/// The atlas keeps its pixels in the CPU's memory. The caller copies the parts <see cref="AtlasPage.DirtyRows"/> names
/// to its textures before it draws.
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
    public const int ColorBin = SubpixelBins;

    /// <summary>
    /// The largest number of glyphs with no pixels, such as spaces, that are remembered. They take no room in a page, so
    /// they never leave with a row, and are forgotten all at once beyond this.
    /// </summary>
    private const int MaxEmptyGlyphs = 8192;

    /// <summary>The DirectWrite factory that rasterizes glyphs.</summary>
    private readonly IDWriteFactory2* _factory;

    /// <summary>Picks the rows that leave a full page.</summary>
    private readonly IGlyphEvictionStrategy _eviction;

    /// <summary>The pages: the coverage page, then the color pages added so far.</summary>
    private readonly List<AtlasPage> _pages = [new AtlasPage(Size, 1)];

    /// <summary>Rasterizes color glyphs.</summary>
    private readonly ColorGlyphRasterizer _color = new();

    /// <summary>The DirectWrite font face of each font face drawn so far.</summary>
    private readonly Dictionary<FontFace, Face> _faces = [];

    /// <summary>Every glyph the atlas holds, including the ones with no pixels.</summary>
    private readonly Dictionary<GlyphKey, Entry> _glyphs = [];

    /// <summary>The buffer DirectWrite rasterizes one glyph into, tightly packed.</summary>
    private byte[] _scratch = new byte[64 * 64];

    /// <summary>The number of the draw pass being prepared.</summary>
    private long _pass = 1;

    /// <summary>The number of glyphs with no pixels among <see cref="_glyphs"/>.</summary>
    private int _emptyGlyphs;

    /// <summary>Creates an empty atlas with a coverage page and no color page.</summary>
    /// <param name="eviction">Picks the rows that leave a full page.</param>
    /// <exception cref="System.Runtime.InteropServices.COMException">DirectWrite failed.</exception>
    public GlyphAtlas(IGlyphEvictionStrategy eviction)
    {
        IDWriteFactory2* factory;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        _factory = factory;
        _eviction = eviction;
    }

    /// <summary>Gets the number of pages: the coverage page and the color pages added so far.</summary>
    public int PageCount => _pages.Count;

    /// <summary>Gets the number of glyph pictures rasterized into pages since the atlas was created.</summary>
    public long Rasterized { get; private set; }

    /// <summary>Gets the number of glyph pictures that left pages since the atlas was created.</summary>
    public long Evicted { get; private set; }

    /// <summary>Gets a page.</summary>
    /// <param name="index">The index of the page: <c>0</c> for the coverage page, and from <c>1</c> for the color pages.</param>
    /// <returns>The page.</returns>
    public AtlasPage GetPage(int index) => _pages[index];

    /// <summary>Gets a glyph, rasterizing it into the atlas when the atlas does not hold it.</summary>
    /// <param name="face">The font face.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="bin">The horizontal offset within the pixel, in steps of one <see cref="SubpixelBins"/>th of a pixel.</param>
    /// <param name="image">The glyph's place in the atlas, with a width of <c>0</c> when it has no pixels, such as a space.</param>
    /// <returns>
    /// <see langword="false"/> when no room can be made for the glyph while the current pass keeps its rows. After
    /// <see cref="EndPass"/> the next call for the glyph succeeds.
    /// </returns>
    /// <exception cref="System.Runtime.InteropServices.COMException">DirectWrite failed.</exception>
    public bool TryGet(FontFace face, float size, ushort glyph, int bin, out AtlasGlyph image)
    {
        var key = new GlyphKey(face, size, glyph, (byte)bin);
        if (_glyphs.TryGetValue(key, out var entry))
        {
            if (entry.Row is not null)
                entry.Row.LastPass = _pass;

            image = entry.Image;

            return true;
        }

        var opened = GetFace(face);
        if (opened.IsColor)
        {
            var placement = TryAddColor(opened.Pointer, key, out image);
            if (placement != Placement.NotColor)
                return placement == Placement.Placed;
        }

        return TryAddCoverage(opened.Pointer, key, out image);
    }

    /// <summary>Ends the draw pass being prepared, so the rows it drew from may leave for the glyphs of a later one.</summary>
    public void EndPass() => _pass++;

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var face in _faces.Values)
            face.Pointer->Release();

        foreach (var page in _pages)
            page.Dispose();

        _factory->Release();
    }

    /// <summary>Adds a color glyph for a position within the pixel, rasterizing its picture into a color page when the atlas does not hold it.</summary>
    /// <param name="face">The DirectWrite font face, of a color font.</param>
    /// <param name="key">The glyph and the position asked for.</param>
    /// <param name="image">The glyph's place in the atlas, moved to the nearest whole pixel.</param>
    /// <returns><see cref="Placement.NotColor"/> when the glyph has no colors, or its picture is too large for a color page.</returns>
    private Placement TryAddColor(IDWriteFontFace* face, GlyphKey key, out AtlasGlyph image)
    {
        var color = key with { Bin = ColorBin };
        if (!_glyphs.TryGetValue(color, out var entry))
        {
            image = default;
            if (!_color.TryRasterize(_factory, face, key.Size, key.Glyph, out var bounds, out var pixels))
                return Placement.NotColor;

            if (!pixels.IsEmpty)
            {
                var width = bounds.right - bounds.left;
                var height = bounds.bottom - bounds.top;
                if (width > ColorSize - 2 || height > ColorSize - 2)
                    return Placement.NotColor;

                var (row, page, x, y) = AddColorPicture(pixels, width, height);
                if (row is null)
                    return Placement.NoRoom;

                entry = new Entry(new AtlasGlyph((short)x, (short)y, (short)width, (short)height, (short)bounds.left, (short)bounds.top, (byte)page), row);
            }

            Add(color, entry);
        }

        // The pen position was floored to a whole pixel, so the second half of the pixel rounds up to the next.
        image = key.Bin >= SubpixelBins / 2 ? entry.Image with { Left = (short)(entry.Image.Left + 1) } : entry.Image;
        Add(key, entry with { Image = image });

        return Placement.Placed;
    }

    /// <summary>Copies a color picture into a color page, adding a page or evicting rows when none has room.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="width">The width, in pixels, which an empty page has room for.</param>
    /// <param name="height">The height, in pixels, which an empty page has room for.</param>
    /// <returns>The row that holds the picture, or <see langword="null"/> when no room can be made, the index of its page and its top-left corner.</returns>
    private (AtlasRow? Row, int Page, int X, int Y) AddColorPicture(ReadOnlySpan<byte> pixels, int width, int height)
    {
        int x, y;
        for (var i = 1; i < _pages.Count; i++)
        {
            if (_pages[i].TryAdd(pixels, width, height, out x, out y) is { } row)
                return (row, i, x, y);
        }

        int page;
        if (_pages.Count <= MaxColorPages)
        {
            page = _pages.Count;
            _pages.Add(new AtlasPage(ColorSize, 4));
        }
        else
        {
            page = MakeRoom(1, _pages.Count, height);
            if (page < 0)
                return default;
        }

        var added = _pages[page].TryAdd(pixels, width, height, out x, out y);

        return (added, page, x, y);
    }

    /// <summary>Rasterizes one glyph as coverage with grayscale antialiasing and packs it into the coverage page.</summary>
    /// <param name="face">The DirectWrite font face.</param>
    /// <param name="key">The glyph and the position.</param>
    /// <param name="image">The glyph's place in the atlas.</param>
    /// <returns><see langword="false"/> when no room can be made for the glyph.</returns>
    private bool TryAddCoverage(IDWriteFontFace* face, GlyphKey key, out AtlasGlyph image)
    {
        image = default;
        var advance = 0f;
        var glyph = key.Glyph;
        var run = new DWRITE_GLYPH_RUN
        {
            fontFace = face,
            fontEmSize = key.Size,
            glyphCount = 1,
            glyphIndices = &glyph,
            glyphAdvances = &advance,
        };
        IDWriteGlyphRunAnalysis* analysis;
        Direct3D12Surface.ThrowIfFailed(_factory->CreateGlyphRunAnalysis(&run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL,
            DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DEFAULT,
            DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, (float)key.Bin / SubpixelBins, 0f, &analysis));

        try
        {
            // With grayscale antialiasing, the 1x1 texture holds one byte of coverage per pixel.
            RECT bounds;
            Direct3D12Surface.ThrowIfFailed(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds));
            var width = bounds.right - bounds.left;
            var height = bounds.bottom - bounds.top;
            if (width <= 0 || height <= 0 || !_pages[0].CanHold(width, height))
            {
                Add(key, default);

                return true;
            }

            if (_scratch.Length < width * height)
                _scratch = new byte[width * height];

            fixed (byte* scratch = _scratch)
                Direct3D12Surface.ThrowIfFailed(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds, scratch, (uint)(width * height)));

            var pixels = _scratch.AsSpan(0, width * height);
            Probe(face, key, bounds, pixels);
            var row = _pages[0].TryAdd(pixels, width, height, out var x, out var y);
            if (row is null)
            {
                if (MakeRoom(0, 1, height) < 0)
                    return false;

                row = _pages[0].TryAdd(pixels, width, height, out x, out y);
            }

            image = new AtlasGlyph((short)x, (short)y, (short)width, (short)height, (short)bounds.left, (short)bounds.top);
            Add(key, new Entry(image, row));

            return true;
        }
        finally
        {
            analysis->Release();
        }
    }

    /// <summary>Probe.</summary>
    /// <param name="factory">Probe.</param>
    /// <param name="face">Probe.</param>
    /// <param name="size">Probe.</param>
    /// <param name="glyph">Probe.</param>
    /// <param name="offset">Probe.</param>
    /// <param name="bounds">Probe.</param>
    /// <returns>Probe.</returns>
    private static byte[] Raster(IDWriteFactory2* factory, IDWriteFontFace* face, float size, ushort glyph, float offset, out RECT bounds)
    {
        var advance = 0f;
        var run = new DWRITE_GLYPH_RUN { fontFace = face, fontEmSize = size, glyphCount = 1, glyphIndices = &glyph, glyphAdvances = &advance };
        IDWriteGlyphRunAnalysis* analysis;
        Direct3D12Surface.ThrowIfFailed(factory->CreateGlyphRunAnalysis(&run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL,
            DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DEFAULT,
            DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, offset, 0f, &analysis));
        try
        {
            RECT b;
            Direct3D12Surface.ThrowIfFailed(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b));
            var data = new byte[Math.Max(0, (b.right - b.left) * (b.bottom - b.top))];
            fixed (byte* p = data)
                Direct3D12Surface.ThrowIfFailed(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b, p, (uint)data.Length));

            bounds = b;

            return data;
        }
        finally
        {
            analysis->Release();
        }
    }

    /// <summary>Probe.</summary>
    /// <param name="name">Probe.</param>
    /// <param name="first">Probe.</param>
    /// <param name="bounds">Probe.</param>
    /// <param name="other">Probe.</param>
    /// <param name="otherBounds">Probe.</param>
    private static void Compare(string name, ReadOnlySpan<byte> first, RECT bounds, byte[] other, RECT otherBounds)
    {
        var same = bounds.left == otherBounds.left && bounds.top == otherBounds.top && bounds.right == otherBounds.right && bounds.bottom == otherBounds.bottom && first.SequenceEqual(other);
        GlyphProbe.Experiments.AddOrUpdate(name + (same ? "_same" : "_DIFF"), 1, static (_, v) => v + 1);
    }

    /// <summary>Probe.</summary>
    /// <param name="face">Probe.</param>
    /// <param name="key">Probe.</param>
    /// <param name="bounds">Probe.</param>
    /// <param name="first">Probe.</param>
    private void Experiments(IDWriteFontFace* face, GlyphKey key, RECT bounds, ReadOnlySpan<byte> first)
    {
        var mine = first.ToArray();
        var factory = _factory;
        var faceBits = (nint)face;
        var path = key.Face.File.Path;
        var index = key.Face.File.FaceIndex;
        var size = key.Size;
        var glyph = key.Glyph;
        var offsetThread = 0f;
        Compare("eps", mine, bounds, Raster(factory, face, size, glyph, 0.0001f, out var b1), b1);

        byte[]? other = null;
        RECT b2 = default;
        var thread = new Thread(() =>
        {
            other = Raster((IDWriteFactory2*)(nint)factory, (IDWriteFontFace*)faceBits, size, glyph, offsetThread, out b2);
        });
        thread.Start();
        thread.Join();
        Compare("thread", mine, bounds, other!, b2);

        IDWriteFontFile* file;
        fixed (char* p = path)
            Direct3D12Surface.ThrowIfFailed(factory->CreateFontFileReference(p, null, &file));

        BOOL isSupported;
        DWRITE_FONT_FILE_TYPE fileType;
        DWRITE_FONT_FACE_TYPE faceType;
        uint faceCount;
        Direct3D12Surface.ThrowIfFailed(file->Analyze(&isSupported, &fileType, &faceType, &faceCount));
        IDWriteFontFace* fresh;
        Direct3D12Surface.ThrowIfFailed(factory->CreateFontFace(faceType, 1, &file, (uint)index, DWRITE_FONT_SIMULATIONS.DWRITE_FONT_SIMULATIONS_NONE, &fresh));
        Compare("newface", mine, bounds, Raster(factory, fresh, size, glyph, 0f, out var b3), b3);

        IDWriteFactory2* isolated;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_ISOLATED, __uuidof<IDWriteFactory2>(), (IUnknown**)&isolated));
        IDWriteFontFile* file2;
        fixed (char* p = path)
            Direct3D12Surface.ThrowIfFailed(isolated->CreateFontFileReference(p, null, &file2));

        IDWriteFontFace* fresh2;
        Direct3D12Surface.ThrowIfFailed(isolated->CreateFontFace(faceType, 1, &file2, (uint)index, DWRITE_FONT_SIMULATIONS.DWRITE_FONT_SIMULATIONS_NONE, &fresh2));
        var viaIsolated = Raster(isolated, fresh2, size, glyph, 0f, out var b4);
        Compare("isolated", mine, bounds, viaIsolated, b4);
        Compare("isolated_twice", viaIsolated, b4, Raster(isolated, fresh2, size, glyph, 0f, out var b5), b5);
        fresh2->Release();
        file2->Release();
        isolated->Release();
        fresh->Release();
        file->Release();
    }

    /// <summary>Probe.</summary>
    /// <param name="face">Probe.</param>
    /// <param name="key">Probe.</param>
    /// <param name="bounds">Probe.</param>
    /// <param name="first">Probe.</param>
    private void Probe(IDWriteFontFace* face, GlyphKey key, RECT bounds, ReadOnlySpan<byte> first)
    {
        Interlocked.Increment(ref GlyphProbe.Total);
        var glyph = key.Glyph;
        var advance = 0f;
        var run = new DWRITE_GLYPH_RUN { fontFace = face, fontEmSize = key.Size, glyphCount = 1, glyphIndices = &glyph, glyphAdvances = &advance };
        IDWriteGlyphRunAnalysis* analysis;
        Direct3D12Surface.ThrowIfFailed(_factory->CreateGlyphRunAnalysis(&run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL,
            DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DEFAULT,
            DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, (float)key.Bin / SubpixelBins, 0f, &analysis));
        try
        {
            RECT b2;
            Direct3D12Surface.ThrowIfFailed(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b2));
            var again = new byte[first.Length];
            var same = b2.left == bounds.left && b2.top == bounds.top && b2.right == bounds.right && b2.bottom == bounds.bottom;
            if (same)
            {
                fixed (byte* p = again)
                    Direct3D12Surface.ThrowIfFailed(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b2, p, (uint)again.Length));
            }

            var name = $"{key.Size:R}/{key.Glyph}/{key.Bin}";
            if (!same || !first.SequenceEqual(again))
            {
                Interlocked.Increment(ref GlyphProbe.Immediate);
                var n = 0;
                var max = 0;
                if (same)
                {
                    for (var i = 0; i < again.Length; i++)
                    {
                        if (again[i] != first[i])
                        {
                            n++;
                            max = Math.Max(max, Math.Abs(again[i] - first[i]));
                        }
                    }
                }

                GlyphProbe.Log.Enqueue($"IMM {name} boundsSame={same} diffBytes={n} maxDiff={max} evicted={Evicted}");
            }

            var hash = GlyphProbe.Hash(first) ^ ((long)bounds.left << 40) ^ ((long)bounds.top << 20) ^ bounds.right ^ ((long)bounds.bottom << 10);
            GlyphProbe.Record(name, hash, first.ToArray(), bounds.right - bounds.left, $"a{GetHashCode() % 10000}t{Environment.CurrentManagedThreadId}e{Evicted}");
            if (key.Glyph == 36 && key.Bin == 0)
                Experiments(face, key, bounds, first);

            var seen = GlyphProbe.Seen.AddOrUpdate(name, (hash, 1), (_, old) => (old.Hash, old.Count + 1));
            if (seen.Hash != hash)
            {
                Interlocked.Increment(ref GlyphProbe.CrossTime);
                GlyphProbe.Log.Enqueue($"XT {name} count={seen.Count} evicted={Evicted} bounds={bounds.left},{bounds.top},{bounds.right},{bounds.bottom}");
            }
        }
        finally
        {
            analysis->Release();
        }
    }

    /// <summary>Remembers a glyph, and marks its row as drawn from by the current pass.</summary>
    /// <param name="key">The key the glyph is found by.</param>
    /// <param name="entry">The glyph.</param>
    private void Add(GlyphKey key, Entry entry)
    {
        if (entry.Row is null)
        {
            if (_emptyGlyphs == MaxEmptyGlyphs)
                ForgetEmptyGlyphs();

            _emptyGlyphs++;
        }
        else
        {
            entry.Row.Keys.Add(key);
            if (key.Bin == ColorBin || entry.Image.Page == 0)
                Rasterized++;

            entry.Row.LastPass = _pass;
        }

        _glyphs.Add(key, entry);
    }

    /// <summary>Forgets every glyph with no pixels.</summary>
    private void ForgetEmptyGlyphs()
    {
        foreach (var (key, entry) in _glyphs)
        {
            if (entry.Row is null)
                _glyphs.Remove(key);
        }

        _emptyGlyphs = 0;
    }

    /// <summary>Evicts rows of one of some pages, so a glyph fits it.</summary>
    /// <param name="start">The index of the first page the glyph may go to.</param>
    /// <param name="end">The index after the last such page.</param>
    /// <param name="height">The glyph's height, in pixels.</param>
    /// <returns>The index of the page that now has room, or <c>-1</c> when the current pass must end first.</returns>
    private int MakeRoom(int start, int end, int height)
    {
        var page = Select(_eviction, start, end, height, out var selection);
        if (page < 0)
        {
            for (var i = start; i < end; i++)
            {
                if (_pages[i].IsDrawnFrom(_pass))
                    return -1;
            }

            // With no row in use, ending the pass would free nothing more, so a glyph the strategy declines still gets room.
            page = Select(LeastRecentGlyphEvictionStrategy.Default, start, end, height, out selection);
        }

        for (var i = selection.First; i < selection.First + selection.Count; i++)
        {
            var row = _pages[page].GetRow(i);
            foreach (var key in row.Keys)
                _glyphs.Remove(key);

            Evicted += row.Glyphs;
        }

        _pages[page].Clear(selection.First, selection.Count);

        return page;
    }

    /// <summary>Asks a strategy about each of some pages, and takes the choice whose most recently drawn row is oldest.</summary>
    /// <param name="strategy">The strategy.</param>
    /// <param name="start">The index of the first page.</param>
    /// <param name="end">The index after the last page.</param>
    /// <param name="height">The glyph's height, in pixels.</param>
    /// <param name="best">The rows picked.</param>
    /// <returns>The index of the page of the rows picked, or <c>-1</c> when the strategy picked none.</returns>
    private int Select(IGlyphEvictionStrategy strategy, int start, int end, int height, out AtlasSelection best)
    {
        best = default;
        var page = -1;
        for (var i = start; i < end; i++)
        {
            if (_pages[i].TrySelect(strategy, height, _pass, out var selection) && (page < 0 || selection.Age > best.Age))
                (page, best) = (i, selection);
        }

        return page;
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

    /// <summary>What became of a color glyph.</summary>
    private enum Placement
    {
        /// <summary>The atlas holds its picture.</summary>
        Placed,

        /// <summary>No room can be made for its picture before the pass ends.</summary>
        NoRoom,

        /// <summary>It is to be drawn as coverage.</summary>
        NotColor,
    }

    /// <summary>A glyph the atlas holds.</summary>
    /// <param name="Image">The glyph's place in the atlas.</param>
    /// <param name="Row">The row that holds its pixels, or <see langword="null"/> for a glyph with none.</param>
    private readonly record struct Entry(AtlasGlyph Image, AtlasRow? Row);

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
