using System.Reflection;
using System.Runtime.InteropServices;
using HarfBuzzSharp;
using HbBuffer = HarfBuzzSharp.Buffer;

namespace ChatListSpike;

/// <summary>PROTOTYPE. Loads the app's own libHarfBuzzSharp and checks its version, as issue 02 recommends.</summary>
public static partial class HarfBuzzLoader
{
    private const string Library = "libHarfBuzzSharp";
    private static bool _loaded;

    /// <summary>Loads the library from the app folder and fails if it is not version 15.</summary>
    public static void Load()
    {
        if (_loaded)
            return;

        var path = Path.Combine(AppContext.BaseDirectory, Library + ".dll");
        var handle = NativeLibrary.Load(path);
        DllImportResolver resolver = (name, _, _) => name == Library ? handle : 0;
        NativeLibrary.SetDllImportResolver(typeof(Blob).Assembly, resolver);
        NativeLibrary.SetDllImportResolver(typeof(HarfBuzzLoader).Assembly, resolver);
        _loaded = true;

        var version = Marshal.PtrToStringUTF8(Version()) ?? "";
        if (!version.StartsWith("15.", StringComparison.Ordinal))
            throw new InvalidOperationException($"Expected HarfBuzz 15 from {path}, found {version}.");
    }

    [LibraryImport(Library, EntryPoint = "hb_version_string")]
    private static partial nint Version();

    [LibraryImport(Library, EntryPoint = "hb_shape")]
    internal static partial void Shape(nint font, nint buffer, nint features, uint featureCount);
}

/// <summary>PROTOTYPE. Shapes one line of Segoe UI text into caller-owned spans. Shared by both variants.</summary>
public sealed class Shaper : IDisposable
{
    private readonly Blob _blob;
    private readonly Face _face;
    private readonly Font _font;
    private readonly HbBuffer _buffer = new();

    /// <summary>Creates a Shaper for Segoe UI at <see cref="Scenario.FontSize"/>.</summary>
    public Shaper()
    {
        _blob = Blob.FromFile(FontPath);
        _face = new Face(_blob, 0);
        _font = new Font(_face);
        _font.SetScale((int)(Scenario.FontSize * 64), (int)(Scenario.FontSize * 64));
    }

    /// <summary>Gets the path of the font file both variants use.</summary>
    public static string FontPath => @"C:\Windows\Fonts\segoeui.ttf";

    /// <summary>Shapes <paramref name="text"/> and returns the glyph count; pen positions are in pixels from the line start.</summary>
    public int Shape(ReadOnlySpan<char> text, Span<ushort> glyphs, Span<float> x, out float width)
    {
        _buffer.ClearContents();
        _buffer.AddUtf16(text);
        _buffer.Direction = Direction.LeftToRight;
        _buffer.Script = Script.Latin;
        HarfBuzzLoader.Shape(_font.Handle, _buffer.Handle, 0, 0);

        var infos = _buffer.GetGlyphInfoSpan();
        var positions = _buffer.GetGlyphPositionSpan();
        var pen = 0;
        for (var i = 0; i < infos.Length; i++)
        {
            glyphs[i] = (ushort)infos[i].Codepoint;
            x[i] = (pen + positions[i].XOffset) / 64f;
            pen += positions[i].XAdvance;
        }

        width = pen / 64f;
        return infos.Length;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _buffer.Dispose();
        _font.Dispose();
        _face.Dispose();
        _blob.Dispose();
    }
}
