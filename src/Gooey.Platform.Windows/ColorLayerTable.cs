using System.Buffers.Binary;
using HarfBuzzSharp;
using HarfBuzzFont = HarfBuzzSharp.Font;

namespace Gooey.Platform.Windows;

/// <summary>The color glyphs of a face that are made of layers, as its <c>COLR</c> table of version 0 lists them.</summary>
/// <remarks>
/// <para>
/// These are the layers the GPU backend draws. A font may also give such a glyph a <c>COLR</c> version 1 paint, which
/// HarfBuzz then measures instead, and which may be smaller than the layers.
/// </para>
/// </remarks>
internal sealed class ColorLayerTable
{
    /// <summary>The glyphs that are made of layers, in ascending order.</summary>
    private readonly ushort[] _glyphs;

    /// <summary>The first layer and the number of layers of each glyph in <see cref="_glyphs"/>.</summary>
    private readonly (int First, int Count)[] _ranges;

    /// <summary>The glyph of each layer.</summary>
    private readonly ushort[] _layers;

    /// <summary>Creates a table of glyphs and their layers.</summary>
    /// <param name="glyphs">The glyphs, in ascending order.</param>
    /// <param name="ranges">The first layer and the number of layers of each glyph.</param>
    /// <param name="layers">The glyph of each layer.</param>
    private ColorLayerTable(ushort[] glyphs, (int First, int Count)[] ranges, ushort[] layers)
    {
        _glyphs = glyphs;
        _ranges = ranges;
        _layers = layers;
    }

    /// <summary>Reads the table of a face that has color glyphs Gooey can draw: a <c>CPAL</c> table, and a <c>COLR</c> table with glyphs made of layers.</summary>
    /// <param name="face">The HarfBuzz face.</param>
    /// <returns>The table, or <see langword="null"/> for a face without such glyphs or with a damaged table.</returns>
    public static ColorLayerTable? Read(Face face)
    {
        var tags = face.Tables;
        var colr = Tag.Parse("COLR");
        if (!tags.Contains(colr) || !tags.Contains(Tag.Parse("CPAL")))
            return null;

        using var blob = face.ReferenceTable(colr);
        var table = blob.AsSpan();
        if (table.Length < 14)
            return null;

        // A table of version 1 may have no glyphs made of layers at all.
        int glyphCount = BinaryPrimitives.ReadUInt16BigEndian(table[2..]);
        long glyphOffset = BinaryPrimitives.ReadUInt32BigEndian(table[4..]);
        long layerOffset = BinaryPrimitives.ReadUInt32BigEndian(table[8..]);
        int layerCount = BinaryPrimitives.ReadUInt16BigEndian(table[12..]);
        if (glyphCount == 0 || glyphOffset + (glyphCount * 6L) > table.Length || layerOffset + (layerCount * 4L) > table.Length)
            return null;

        var glyphs = new ushort[glyphCount];
        var ranges = new (int First, int Count)[glyphCount];
        for (var i = 0; i < glyphCount; i++)
        {
            var record = table[(int)(glyphOffset + (i * 6))..];
            int first = BinaryPrimitives.ReadUInt16BigEndian(record[2..]);
            int count = BinaryPrimitives.ReadUInt16BigEndian(record[4..]);
            if (first + count > layerCount)
                return null;

            glyphs[i] = BinaryPrimitives.ReadUInt16BigEndian(record);
            ranges[i] = (first, count);
        }

        var layers = new ushort[layerCount];
        for (var i = 0; i < layerCount; i++)
            layers[i] = BinaryPrimitives.ReadUInt16BigEndian(table[(int)(layerOffset + (i * 4))..]);

        return new ColorLayerTable(glyphs, ranges, layers);
    }

    /// <summary>Grows the extents of a glyph until they hold the outline of each of its layers.</summary>
    /// <param name="font">The HarfBuzz font of the face.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="extents">The extents, in font units, upwards from the baseline; unchanged for a glyph without layers.</param>
    public void Extend(HarfBuzzFont font, uint glyph, ref GlyphExtents extents)
    {
        var index = Array.BinarySearch(_glyphs, (ushort)glyph);
        if (index < 0)
            return;

        var (first, count) = _ranges[index];
        for (var i = first; i < first + count; i++)
        {
            if (!font.TryGetGlyphExtents(_layers[i], out var layer) || layer.Width == 0 || layer.Height == 0)
                continue;

            if (extents.Width == 0 || extents.Height == 0)
            {
                extents = layer;
                continue;
            }

            // The height of a glyph is negative, because it reaches downwards from its top.
            var left = Math.Min(extents.XBearing, layer.XBearing);
            var top = Math.Max(extents.YBearing, layer.YBearing);
            var right = Math.Max(extents.XBearing + extents.Width, layer.XBearing + layer.Width);
            var bottom = Math.Min(extents.YBearing + extents.Height, layer.YBearing + layer.Height);
            extents = new GlyphExtents { XBearing = left, YBearing = top, Width = right - left, Height = bottom - top };
        }
    }
}
