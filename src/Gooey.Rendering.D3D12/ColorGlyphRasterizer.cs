using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Rasterizes color glyphs: DirectWrite splits a glyph into layers of one color each, which are composed into one picture.</summary>
/// <remarks>
/// <para>
/// Layers are the ones of the <c>COLR</c> table of version 0, painted in the first palette of the font, and composed in
/// gamma-encoded sRGB into premultiplied pixels in the order blue, green, red and alpha. A layer that asks for the color
/// of the text is painted black, so the picture of a glyph never depends on the Text color; a glyph whose every layer
/// asks for it is not a color glyph, and is drawn as coverage in the Text color.
/// </para>
/// <para>
/// A glyph is rasterized once, so the buffers grow to the largest glyph and are reused.
/// </para>
/// </remarks>
internal sealed unsafe class ColorGlyphRasterizer
{
    /// <summary>The palette index of a layer painted in the color of the text.</summary>
    private const int TextColorIndex = 0xFFFF;

    /// <summary>The layers of the glyph being rasterized.</summary>
    private readonly List<Layer> _layers = [];

    /// <summary>The coverage of every layer of the glyph being rasterized, one after another.</summary>
    private byte[] _coverage = new byte[64 * 64];

    /// <summary>The composed picture.</summary>
    private byte[] _pixels = new byte[64 * 64 * 4];

    /// <summary>Rasterizes one glyph in color, if it has colors of its own.</summary>
    /// <param name="factory">The DirectWrite factory.</param>
    /// <param name="face">The DirectWrite font face, of a color font.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="bounds">The pixels the picture covers, from the pen position on the baseline; empty when no layer has pixels.</param>
    /// <param name="pixels">The premultiplied pixels of the picture, row by row, valid until the next call.</param>
    /// <returns><see langword="false"/> when the glyph is not a color glyph.</returns>
    /// <exception cref="COMException">DirectWrite failed.</exception>
    public bool TryRasterize(IDWriteFactory2* factory, IDWriteFontFace* face, float size, ushort glyph, out RECT bounds, out ReadOnlySpan<byte> pixels)
    {
        bounds = default;
        pixels = default;

        var advance = 0f;
        var run = new DWRITE_GLYPH_RUN
        {
            fontFace = face,
            fontEmSize = size,
            glyphCount = 1,
            glyphIndices = &glyph,
            glyphAdvances = &advance,
        };
        IDWriteColorGlyphRunEnumerator* layers;
        var result = factory->TranslateColorGlyphRun(0f, 0f, &run, null, DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, null, 0, &layers);
        if (result == DWRITE.DWRITE_E_NOCOLOR)
            return false;

        Direct3D12Surface.ThrowIfFailed(result);

        _layers.Clear();
        var used = 0;
        var isColored = false;
        try
        {
            while (true)
            {
                BOOL hasRun;
                Direct3D12Surface.ThrowIfFailed(layers->MoveNext(&hasRun));
                if (!hasRun)
                    break;

                DWRITE_COLOR_GLYPH_RUN* layer;
                Direct3D12Surface.ThrowIfFailed(layers->GetCurrentRun(&layer));
                var isTextColor = layer->paletteIndex == TextColorIndex;
                var color = isTextColor ? new Color(0f, 0f, 0f) : new Color(layer->runColor.r, layer->runColor.g, layer->runColor.b, layer->runColor.a);
                isColored |= !isTextColor;
                Cover(factory, &layer->glyphRun, layer->baselineOriginX, layer->baselineOriginY, color, ref used);
            }
        }
        finally
        {
            layers->Release();
        }

        if (!isColored)
            return false;

        pixels = Compose(out bounds);

        return true;
    }

    /// <summary>Converts a channel from the range of zero to one to a byte.</summary>
    /// <param name="value">The channel.</param>
    /// <returns>The byte, clamped to its range.</returns>
    private static int ToByte(float value) => (int)((Math.Clamp(value, 0f, 1f) * 255f) + 0.5f);

    /// <summary>Divides a product of two bytes by 255, rounding to the nearest.</summary>
    /// <param name="value">The product.</param>
    /// <returns>The quotient.</returns>
    private static int Divide255(int value) => (value + 127) / 255;

    /// <summary>Rasterizes the coverage of one layer with grayscale antialiasing and keeps it.</summary>
    /// <param name="factory">The DirectWrite factory.</param>
    /// <param name="run">The glyphs of the layer.</param>
    /// <param name="x">The horizontal position of the baseline origin of the layer, in pixels.</param>
    /// <param name="y">The vertical position of the baseline origin of the layer, in pixels.</param>
    /// <param name="color">The color of the layer.</param>
    /// <param name="used">The bytes of coverage kept so far.</param>
    private void Cover(IDWriteFactory2* factory, DWRITE_GLYPH_RUN* run, float x, float y, Color color, ref int used)
    {
        IDWriteGlyphRunAnalysis* analysis;
        Direct3D12Surface.ThrowIfFailed(factory->CreateGlyphRunAnalysis(run, null, DWRITE_RENDERING_MODE.DWRITE_RENDERING_MODE_NATURAL_SYMMETRIC,
            DWRITE_MEASURING_MODE.DWRITE_MEASURING_MODE_NATURAL, DWRITE_GRID_FIT_MODE.DWRITE_GRID_FIT_MODE_DISABLED,
            DWRITE_TEXT_ANTIALIAS_MODE.DWRITE_TEXT_ANTIALIAS_MODE_GRAYSCALE, x, y, &analysis));

        try
        {
            RECT bounds;
            Direct3D12Surface.ThrowIfFailed(analysis->GetAlphaTextureBounds(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds));
            var length = (bounds.right - bounds.left) * (bounds.bottom - bounds.top);
            if (bounds.right <= bounds.left || bounds.bottom <= bounds.top)
                return;

            if (_coverage.Length < used + length)
                Array.Resize(ref _coverage, Math.Max(used + length, _coverage.Length * 2));

            fixed (byte* coverage = &_coverage[used])
                Direct3D12Surface.ThrowIfFailed(analysis->CreateAlphaTexture(DWRITE_TEXTURE_TYPE.DWRITE_TEXTURE_ALIASED_1x1, &bounds, coverage, (uint)length));

            _layers.Add(new Layer(bounds, used, color));
            used += length;
        }
        finally
        {
            analysis->Release();
        }
    }

    /// <summary>Composes the kept layers, the first at the bottom.</summary>
    /// <param name="bounds">The pixels the picture covers.</param>
    /// <returns>The premultiplied pixels.</returns>
    private ReadOnlySpan<byte> Compose(out RECT bounds)
    {
        bounds = default;
        if (_layers.Count == 0)
            return default;

        bounds = _layers[0].Bounds;
        foreach (var layer in _layers)
        {
            bounds.left = Math.Min(bounds.left, layer.Bounds.left);
            bounds.top = Math.Min(bounds.top, layer.Bounds.top);
            bounds.right = Math.Max(bounds.right, layer.Bounds.right);
            bounds.bottom = Math.Max(bounds.bottom, layer.Bounds.bottom);
        }

        var width = bounds.right - bounds.left;
        var length = width * (bounds.bottom - bounds.top) * 4;
        if (_pixels.Length < length)
            _pixels = new byte[Math.Max(length, _pixels.Length * 2)];

        _pixels.AsSpan(0, length).Clear();
        foreach (var layer in _layers)
        {
            var (red, green, blue, alpha) = (ToByte(layer.Color.R), ToByte(layer.Color.G), ToByte(layer.Color.B), ToByte(layer.Color.A));
            var source = layer.Offset;
            for (var y = layer.Bounds.top; y < layer.Bounds.bottom; y++)
            {
                var target = (((y - bounds.top) * width) + layer.Bounds.left - bounds.left) * 4;
                for (var x = layer.Bounds.left; x < layer.Bounds.right; x++, target += 4)
                {
                    var opacity = Divide255(_coverage[source++] * alpha);
                    if (opacity == 0)
                        continue;

                    var rest = 255 - opacity;
                    _pixels[target] = (byte)(Divide255(blue * opacity) + Divide255(_pixels[target] * rest));
                    _pixels[target + 1] = (byte)(Divide255(green * opacity) + Divide255(_pixels[target + 1] * rest));
                    _pixels[target + 2] = (byte)(Divide255(red * opacity) + Divide255(_pixels[target + 2] * rest));
                    _pixels[target + 3] = (byte)(opacity + Divide255(_pixels[target + 3] * rest));
                }
            }
        }

        return _pixels.AsSpan(0, length);
    }

    /// <summary>One layer of the glyph being rasterized.</summary>
    /// <param name="Bounds">The pixels it covers, from the pen position on the baseline.</param>
    /// <param name="Offset">The index of its first byte of coverage.</param>
    /// <param name="Color">The color it is painted in.</param>
    private readonly record struct Layer(RECT Bounds, int Offset, Color Color);
}
