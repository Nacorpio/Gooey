using System.Collections.Concurrent;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Probe.</summary>
public static unsafe class GlyphProbe
{
    /// <summary>Probe.</summary>
    public static readonly ConcurrentQueue<string> Log = new();

    /// <summary>Probe.</summary>
    public static readonly ConcurrentDictionary<string, (long Hash, int Count)> Seen = new();

    /// <summary>Probe.</summary>
    public static long Total;

    /// <summary>Probe.</summary>
    public static long Immediate;

    /// <summary>Probe.</summary>
    public static long CrossTime;

    /// <summary>Probe.</summary>
    public static readonly ConcurrentDictionary<string, int> Experiments = new();

    /// <summary>Probe.</summary>
    public static readonly ConcurrentDictionary<string, KeyState> States = new();

    /// <summary>Probe.</summary>
    public sealed class KeyState
    {
        /// <summary>Probe.</summary>
        public readonly List<(long Hash, byte[] Data, int Width)> Variants = [];

        /// <summary>Probe.</summary>
        public readonly List<string> Sequence = [];
    }

    /// <summary>Probe.</summary>
    /// <param name="name">Probe.</param>
    /// <param name="hash">Probe.</param>
    /// <param name="data">Probe.</param>
    /// <param name="width">Probe.</param>
    /// <param name="who">Probe.</param>
    public static void Record(string name, long hash, byte[] data, int width, string who)
    {
        var state = States.GetOrAdd(name, static _ => new KeyState());
        lock (state)
        {
            var index = state.Variants.FindIndex(v => v.Hash == hash);
            if (index < 0)
            {
                state.Variants.Add((hash, data, width));
                index = state.Variants.Count - 1;
                if (index > 0)
                {
                    var first = state.Variants[0].Data;
                    var n = 0;
                    var shown = "";
                    for (var i = 0; i < data.Length && i < first.Length; i++)
                    {
                        if (data[i] != first[i])
                        {
                            n++;
                            if (n <= 4)
                                shown += $" ({i % width},{i / width}: v0={first[i]:x2} v{index}={data[i]:x2})";
                        }
                    }

                    Log.Enqueue($"VARIANT {name} #{index} by {who}: {n} bytes differ from #0;{shown}");
                }
            }

            state.Sequence.Add($"{index}@{who}");
        }
    }

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    public static string Sequences()
    {
        var lines = new List<string>();
        foreach (var (name, state) in States)
        {
            lock (state)
            {
                if (state.Variants.Count > 1 && lines.Count < 6)
                    lines.Add($"SEQ {name}: {string.Join(" ", state.Sequence)}");
            }
        }

        lines.Add("EXP " + string.Join(" ", Experiments.OrderBy(static e => e.Key).Select(static e => $"{e.Key}={e.Value}")));

        return string.Join("\n", lines);
    }

    /// <summary>Probe.</summary>
    /// <param name="bytes">Probe.</param>
    /// <returns>Probe.</returns>
    public static long Hash(ReadOnlySpan<byte> bytes)
    {
        var h = 1469598103934665603L;
        foreach (var b in bytes)
            h = (h ^ b) * 1099511628211L;

        return h;
    }

    /// <summary>Probe.</summary>
    /// <param name="path">Probe.</param>
    /// <param name="size">Probe.</param>
    /// <returns>Probe.</returns>
    public static string One(string path, float size)
    {
        IDWriteFactory2* factory;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        IDWriteFontFile* file;
        fixed (char* p = path)
            Direct3D12Surface.ThrowIfFailed(factory->CreateFontFileReference(p, null, &file));

        BOOL isSupported;
        DWRITE_FONT_FILE_TYPE fileType;
        DWRITE_FONT_FACE_TYPE faceType;
        uint faceCount;
        Direct3D12Surface.ThrowIfFailed(file->Analyze(&isSupported, &fileType, &faceType, &faceCount));
        IDWriteFontFace* face;
        Direct3D12Surface.ThrowIfFailed(factory->CreateFontFace(faceType, 1, &file, 0, DWRITE_FONT_SIMULATIONS.DWRITE_FONT_SIMULATIONS_NONE, &face));
        var tag = RasterHash(factory, face, size, 36);
        face->Release();
        file->Release();
        factory->Release();

        return tag;
    }

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    public static string SystemCollection()
    {
        IDWriteFactory2* factory;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        IDWriteFontCollection* collection;
        Direct3D12Surface.ThrowIfFailed(factory->GetSystemFontCollection(&collection, false));
        var count = collection->GetFontFamilyCount();
        collection->Release();
        factory->Release();

        return $"families={count}";
    }

    /// <summary>Probe.</summary>
    public static void CompileShaders() => GlyphRenderer.CompileShaders();

    /// <summary>Probe.</summary>
    /// <param name="label">Probe.</param>
    /// <param name="path">Probe.</param>
    /// <param name="sizes">Probe.</param>
    /// <returns>Probe.</returns>
    public static string Retest(string label, string path, IEnumerable<float> sizes)
    {
        IDWriteFactory2* factory;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        IDWriteFontFile* file;
        fixed (char* p = path)
            Direct3D12Surface.ThrowIfFailed(factory->CreateFontFileReference(p, null, &file));

        BOOL isSupported;
        DWRITE_FONT_FILE_TYPE fileType;
        DWRITE_FONT_FACE_TYPE faceType;
        uint faceCount;
        Direct3D12Surface.ThrowIfFailed(file->Analyze(&isSupported, &fileType, &faceType, &faceCount));
        IDWriteFontFace* face;
        Direct3D12Surface.ThrowIfFailed(factory->CreateFontFace(faceType, 1, &file, 0, DWRITE_FONT_SIMULATIONS.DWRITE_FONT_SIMULATIONS_NONE, &face));
        var sb = new System.Text.StringBuilder(label + ":");
        foreach (var size in sizes)
        {
            ushort glyph = 36;
            var advance = 0f;
            var result = "";
            for (var n = 0; n < 3; n++)
            {
                var run = new DWRITE_GLYPH_RUN { fontFace = face, fontEmSize = size, glyphCount = 1, glyphIndices = &glyph, glyphAdvances = &advance };
                IDWriteGlyphRunAnalysis* analysis;
                Direct3D12Surface.ThrowIfFailed(factory->CreateGlyphRunAnalysis(&run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL,
                    DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DEFAULT,
                    DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, 0f, 0f, &analysis));
                RECT b;
                Direct3D12Surface.ThrowIfFailed(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b));
                var data = new byte[(b.right - b.left) * (b.bottom - b.top)];
                fixed (byte* d = data)
                    Direct3D12Surface.ThrowIfFailed(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b, d, (uint)data.Length));

                analysis->Release();
                var hash = Hash(data) ^ ((long)b.left << 40) ^ ((long)b.top << 20) ^ b.right ^ ((long)b.bottom << 10);
                var name = $"{size:R}/36/0";
                var tag = "?";
                if (States.TryGetValue(name, out var state))
                {
                    lock (state)
                        tag = string.Concat(state.Variants.Select((v, i) => v.Hash == hash ? i.ToString() : ""));

                    if (tag.Length == 0)
                        tag = "new";
                }

                result += tag;
            }

            sb.Append($" {size:R}={result}");
        }

        face->Release();
        file->Release();
        factory->Release();

        return sb.ToString();
    }

    /// <summary>Probe.</summary>
    /// <param name="path">Probe.</param>
    /// <param name="sizes">Probe.</param>
    /// <returns>Probe.</returns>
    public static string Sequence(string path, IEnumerable<float> sizes)
    {
        IDWriteFactory2* factory;
        Direct3D12Surface.ThrowIfFailed(DWriteCreateFactory(DWRITE_FACTORY_TYPE.DWRITE_FACTORY_TYPE_SHARED, __uuidof<IDWriteFactory2>(), (IUnknown**)&factory));
        IDWriteFontFile* file;
        fixed (char* p = path)
            Direct3D12Surface.ThrowIfFailed(factory->CreateFontFileReference(p, null, &file));

        BOOL isSupported;
        DWRITE_FONT_FILE_TYPE fileType;
        DWRITE_FONT_FACE_TYPE faceType;
        uint faceCount;
        Direct3D12Surface.ThrowIfFailed(file->Analyze(&isSupported, &fileType, &faceType, &faceCount));
        IDWriteFontFace* face;
        Direct3D12Surface.ThrowIfFailed(factory->CreateFontFace(faceType, 1, &file, 0, DWRITE_FONT_SIMULATIONS.DWRITE_FONT_SIMULATIONS_NONE, &face));
        var lines = new List<string>();
        foreach (var size in sizes)
        {
            var s1a = RasterHash(factory, face, size, 36);
            var s1b = RasterHash(factory, face, size, 36);
            RasterHash(factory, face, size, 37);
            var s2 = RasterHash(factory, face, size, 36);
            RasterHash(factory, face, size, 42);
            var s3 = RasterHash(factory, face, size, 36);
            foreach (ushort g in new ushort[] { 37, 38, 39, 40, 42 })
                RasterHash(factory, face, size, g);

            var s4 = RasterHash(factory, face, size, 36);
            RasterHash(factory, face, size + 1, 36);
            var s5 = RasterHash(factory, face, size, 36);
            RasterHash(factory, face, size - 1, 40);
            var s6 = RasterHash(factory, face, size, 36);
            lines.Add($"SEQA {size:R}: A,A={s1a},{s1b} B,A={s2} G,A={s3} BCDEG,A={s4} A@+1,A={s5} E@-1,A={s6}");
        }

        face->Release();
        file->Release();
        factory->Release();

        return string.Join("\n", lines);
    }

    /// <summary>Probe.</summary>
    /// <param name="factory">Probe.</param>
    /// <param name="face">Probe.</param>
    /// <param name="s">Probe.</param>
    /// <param name="g">Probe.</param>
    /// <returns>Probe.</returns>
    private static string RasterHash(IDWriteFactory2* factory, IDWriteFontFace* face, float s, ushort g)
    {
        var glyph = g;
        var advance = 0f;
        var run = new DWRITE_GLYPH_RUN { fontFace = face, fontEmSize = s, glyphCount = 1, glyphIndices = &glyph, glyphAdvances = &advance };
        IDWriteGlyphRunAnalysis* analysis;
        Direct3D12Surface.ThrowIfFailed(factory->CreateGlyphRunAnalysis(&run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL,
            DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DEFAULT,
            DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, 0f, 0f, &analysis));
        RECT b;
        Direct3D12Surface.ThrowIfFailed(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b));
        var data = new byte[(b.right - b.left) * (b.bottom - b.top)];
        fixed (byte* d = data)
            Direct3D12Surface.ThrowIfFailed(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &b, d, (uint)data.Length));

        analysis->Release();

        return (Hash(data) & 0xffff).ToString("x4");
    }
}
