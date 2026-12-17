using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using Gooey.Rendering;
using HarfBuzzSharp;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.Windows.Windows;
using HarfBuzzBuffer = HarfBuzzSharp.Buffer;
using HarfBuzzFont = HarfBuzzSharp.Font;

namespace Gooey.Platform.Windows;

/// <summary>The fonts of Windows, found through DirectWrite's system font collection and shaped with HarfBuzz (ADR-0020).</summary>
/// <remarks>
/// <para>
/// Every <see cref="Win32Platform"/> uses <see cref="Shared"/>. The font system is thread-safe, so windows on several
/// UI threads may share it, and it keeps each family it has found, so a family is looked up once per process.
/// </para>
/// <para>
/// A family the system collection lacks is looked up in <see cref="FontFiles"/>, so a package can ship a font file
/// instead of installing it.
/// </para>
/// <para>
/// A face is a color font when its <c>COLR</c> table layers color glyphs (version 0, with a <c>CPAL</c> table), as Segoe
/// UI Emoji does. Fonts that keep color glyphs only as bitmaps, SVG or <c>COLR</c> version 1 paint graphs are not. The ink
/// of a color glyph holds its layers, which are what is drawn, also where the font has a version 1 paint for it too.
/// </para>
/// <para>
/// HarfBuzz is loaded from the app's own <c>libHarfBuzzSharp.dll</c>, never from a copy elsewhere on <c>PATH</c>, and
/// must be version 15 or later.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// if (WindowsFontSystem.Shared.TryFindFace("Segoe UI", out var face))
///     Console.WriteLine(face.File.Path);
/// </code>
/// </example>
public sealed unsafe class WindowsFontSystem : IFontSystem
{
    /// <summary>The oldest HarfBuzz version Gooey was built and tested with.</summary>
    private static readonly Version _minimumHarfBuzz = new(15, 0, 0);

    /// <summary>Guards the loading of HarfBuzz, which may happen once per process.</summary>
    private static readonly Lock _loadGate = new();

    /// <summary>Whether HarfBuzz was loaded and its version checked. Guarded by <see cref="_loadGate"/>.</summary>
    private static bool _harfBuzzLoaded;

    /// <summary>Guards every member, so windows on several UI threads can share the font system.</summary>
    private readonly Lock _gate = new();

    /// <summary>The faces found so far, by family name. A missing family maps to <see langword="null"/>.</summary>
    private readonly Dictionary<string, FontFace?> _faces = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The HarfBuzz font of each face found so far.</summary>
    private readonly Dictionary<FontFace, HarfBuzzFont> _harfBuzzFonts = [];

    /// <summary>The color layers of each color face found so far.</summary>
    private readonly Dictionary<FontFace, ColorLayerTable> _colorLayers = [];

    /// <summary>The buffer every line is shaped in.</summary>
    private HarfBuzzBuffer? _buffer;

    /// <summary>Gets the font system every <see cref="Win32Platform"/> uses.</summary>
    public static WindowsFontSystem Shared { get; } = new();

    /// <inheritdoc/>
    public bool TryFindFace(string family, [NotNullWhen(true)] out FontFace? face)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);

        lock (_gate)
        {
            if (!_faces.TryGetValue(family, out face) || (face is null && FontFiles.TryGet(family, out _)))
            {
                // An installed family wins over a registered file, and a file registered after a miss is still found.
                var file = FindFile(family) ?? (FontFiles.TryGet(family, out var registered) ? registered : null);
                face = file is { } found ? Load(family, found) : null;
                _faces[family] = face;
            }

            return face is not null;
        }
    }

    /// <summary>Opens a face from a font file, whether or not the font is installed.</summary>
    /// <param name="family">The family name of the face.</param>
    /// <param name="file">The file and face index.</param>
    /// <returns>The face, which this font system can shape with.</returns>
    internal FontFace Open(string family, FontFile file)
    {
        lock (_gate)
            return Load(family, file);
    }

    /// <inheritdoc/>
    public bool HasGlyph(FontFace face, Rune character)
    {
        ArgumentNullException.ThrowIfNull(face);

        lock (_gate)
            return Find(face).TryGetNominalGlyph(character.Value, out var glyph) && glyph != 0;
    }

    /// <inheritdoc/>
    public int Shape(FontFace face, float size, ReadOnlySpan<char> text, Span<Glyph> glyphs, out float advance, out Rect ink)
    {
        ArgumentNullException.ThrowIfNull(face);

        lock (_gate)
        {
            var font = Find(face);

            _buffer ??= new HarfBuzzBuffer();
            _buffer.ClearContents();
            _buffer.AddUtf16(text);
            _buffer.GuessSegmentProperties();
            font.Shape(_buffer);

            var infos = _buffer.GetGlyphInfoSpan();
            var positions = _buffer.GetGlyphPositionSpan();
            var scale = size / face.UnitsPerEm;
            var layers = face.HasColorGlyphs ? _colorLayers.GetValueOrDefault(face) : null;
            var pen = 0;
            var fits = infos.Length <= glyphs.Length;
            var left = int.MaxValue;
            var top = int.MaxValue;
            var right = int.MinValue;
            var bottom = int.MinValue;
            for (var i = 0; i < infos.Length; i++)
            {
                // HarfBuzz measures offsets upwards from the baseline, and Gooey measures downwards.
                if (fits)
                    glyphs[i] = new Glyph((ushort)infos[i].Codepoint, (pen + positions[i].XOffset) * scale, -positions[i].YOffset * scale);

                // A glyph whose extents the font does not tell is given an area of two ems and more around its pen position.
                if (!font.TryGetGlyphExtents(infos[i].Codepoint, out var extents))
                    extents = new GlyphExtents { XBearing = -face.UnitsPerEm, YBearing = 2 * face.UnitsPerEm, Width = 3 * face.UnitsPerEm, Height = -3 * face.UnitsPerEm };

                layers?.Extend(font, infos[i].Codepoint, ref extents);

                if (extents.Width != 0 && extents.Height != 0)
                {
                    // HarfBuzz gives the top of a glyph upwards from the baseline, and its height as a negative number.
                    var x = pen + positions[i].XOffset + extents.XBearing;
                    var y = -(positions[i].YOffset + extents.YBearing);
                    left = Math.Min(left, x);
                    right = Math.Max(right, x + extents.Width);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y - extents.Height);
                }

                pen += positions[i].XAdvance;
            }

            advance = pen * scale;
            ink = left > right ? default : new Rect(left * scale, top * scale, (right - left) * scale, (bottom - top) * scale);

            return infos.Length;
        }
    }

    /// <summary>Gets the HarfBuzz font of a face this font system found.</summary>
    /// <param name="face">The font face.</param>
    /// <returns>The HarfBuzz font.</returns>
    /// <exception cref="ArgumentException">The face was not found by this font system.</exception>
    /// <remarks>Call it while holding <see cref="_gate"/>.</remarks>
    private HarfBuzzFont Find(FontFace face) => _harfBuzzFonts.TryGetValue(face, out var font)
        ? font
        : throw new ArgumentException("The font face was not found by this font system.", nameof(face));

    /// <summary>Finds the file of the regular face of a family in the system font collection.</summary>
    /// <param name="family">The family name.</param>
    /// <returns>The file, or <see langword="null"/> when the family is not installed or its file is not on a local disk.</returns>
    private static FontFile? FindFile(string family)
    {
        IDWriteFactory* factory = null;
        IDWriteFontCollection* collection = null;
        IDWriteFontFamily* fontFamily = null;
        IDWriteFont* font = null;
        IDWriteFontFace* fontFace = null;
        IDWriteFontFile* file = null;
        IDWriteFontFileLoader* loader = null;
        IDWriteLocalFontFileLoader* localLoader = null;
        try
        {
            ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory>(), (IUnknown**)&factory));
            ThrowIfFailed(factory->GetSystemFontCollection(&collection, false));

            uint index;
            BOOL exists;
            fixed (char* name = family)
                ThrowIfFailed(collection->FindFamilyName(name, &index, &exists));

            if (!exists)
                return null;

            ThrowIfFailed(collection->GetFontFamily(index, &fontFamily));
            ThrowIfFailed(fontFamily->GetFirstMatchingFont(DWRITE_FONT_WEIGHT.DWRITE_FONT_WEIGHT_NORMAL,
                DWRITE_FONT_STRETCH.DWRITE_FONT_STRETCH_NORMAL, DWRITE_FONT_STYLE.DWRITE_FONT_STYLE_NORMAL, &font));
            ThrowIfFailed(font->CreateFontFace(&fontFace));

            uint fileCount = 1;
            ThrowIfFailed(fontFace->GetFiles(&fileCount, &file));
            ThrowIfFailed(file->GetLoader(&loader));
            if (loader->QueryInterface(__uuidof<IDWriteLocalFontFileLoader>(), (void**)&localLoader).FAILED)
                return null;

            void* key;
            uint keySize;
            ThrowIfFailed(file->GetReferenceKey(&key, &keySize));
            uint length;
            ThrowIfFailed(localLoader->GetFilePathLengthFromKey(key, keySize, &length));
            var buffer = new char[length + 1];
            fixed (char* pointer = buffer)
                ThrowIfFailed(localLoader->GetFilePathFromKey(key, keySize, pointer, length + 1));

            return new FontFile(new string(buffer, 0, (int)length), (int)fontFace->GetIndex());
        }
        finally
        {
            Release(localLoader);
            Release(loader);
            Release(file);
            Release(fontFace);
            Release(font);
            Release(fontFamily);
            Release(collection);
            Release(factory);
        }
    }

    /// <summary>Opens a font file with HarfBuzz and reads the metrics of its face.</summary>
    /// <param name="family">The family name the face was found by.</param>
    /// <param name="file">The file and face index.</param>
    /// <returns>The face.</returns>
    /// <remarks>Call it while holding <see cref="_gate"/>.</remarks>
    private FontFace Load(string family, FontFile file)
    {
        LoadHarfBuzz();

        using var blob = Blob.FromFile(file.Path);
        using var harfBuzzFace = new Face(blob, file.FaceIndex);
        var font = new HarfBuzzFont(harfBuzzFace);
        font.TryGetHorizontalFontExtents(out var extents);

        var layers = ColorLayerTable.Read(harfBuzzFace);
        var face = new FontFace(family, file, harfBuzzFace.UnitsPerEm, extents.Ascender, extents.Descender) { HasColorGlyphs = layers is not null };
        _harfBuzzFonts.Add(face, font);
        if (layers is not null)
            _colorLayers.Add(face, layers);

        return face;
    }

    /// <summary>Makes HarfBuzzSharp load the app's own HarfBuzz library, and checks its version.</summary>
    /// <exception cref="DllNotFoundException">The app folder has no <c>libHarfBuzzSharp.dll</c>.</exception>
    /// <exception cref="InvalidOperationException">The library is older than the version Gooey was built with.</exception>
    private static void LoadHarfBuzz()
    {
        lock (_loadGate)
        {
            if (_harfBuzzLoaded)
                return;

            const string Name = "libHarfBuzzSharp";
            string[] candidates =
            [
                Path.Combine(AppContext.BaseDirectory, Name + ".dll"),
                Path.Combine(AppContext.BaseDirectory, "runtimes", RuntimeInformation.RuntimeIdentifier, "native", Name + ".dll"),
            ];
            var path = candidates.FirstOrDefault(File.Exists)
                ?? throw new DllNotFoundException($"Gooey needs {Name}.dll next to the app, in {AppContext.BaseDirectory}.");

            // Windows would otherwise search PATH, where other programs install older copies of the same library.
            var handle = NativeLibrary.Load(path);
            try
            {
                NativeLibrary.SetDllImportResolver(typeof(Blob).Assembly, (name, _, _) => name == Name ? handle : 0);
            }
            catch (InvalidOperationException)
            {
                // The app has set its own resolver for HarfBuzzSharp, which wins; the version check below still guards it.
            }

            var atLeast = (delegate* unmanaged<uint, uint, uint, int>)NativeLibrary.GetExport(handle, "hb_version_atleast");
            if (atLeast((uint)_minimumHarfBuzz.Major, (uint)_minimumHarfBuzz.Minor, (uint)_minimumHarfBuzz.Build) == 0)
            {
                var versionString = (delegate* unmanaged<sbyte*>)NativeLibrary.GetExport(handle, "hb_version_string");
                var version = Marshal.PtrToStringUTF8((nint)versionString());
                throw new InvalidOperationException($"Gooey needs HarfBuzz {_minimumHarfBuzz} or later, but {path} is version {version}.");
            }

            _harfBuzzLoaded = true;
        }
    }

    /// <summary>Releases a COM object if there is one.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="value">The object, or <see langword="null"/>.</param>
    private static void Release<T>(T* value)
        where T : unmanaged, IUnknown.Interface
    {
        if (value != null)
            value->Release();
    }

    /// <summary>Throws when a DirectWrite call failed.</summary>
    /// <param name="result">The result of the call.</param>
    /// <exception cref="COMException"><paramref name="result"/> is a failure.</exception>
    private static void ThrowIfFailed(HRESULT result)
    {
        if (result.FAILED)
            throw new COMException("DirectWrite failed to look up a font.", result.Value);
    }
}
