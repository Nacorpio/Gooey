using Gooey.Platform;
using Gooey.Rendering;

namespace Gooey;

/// <summary>The Elements of one window, stored as structs in contiguous arrays and addressed by integer ID (ADR-0003).</summary>
/// <remarks>
/// <para>
/// Each column of Element data is its own array, indexed by Element ID, so a frame walks dense memory and allocates
/// nothing. The arrays double in size when they are full, which allocates only while Elements are added.
/// </para>
/// <para>
/// A Box uses the bounds, fill and corner radius columns. A Text uses the bounds, whose position is its origin and
/// whose size is the size of its shaped line, the fill as its color, and the text columns.
/// </para>
/// </remarks>
internal sealed class ElementStore
{
    /// <summary>The number of Elements the arrays hold before they first grow.</summary>
    private const int InitialCapacity = 16;

    /// <summary>The kind of each Element.</summary>
    private ElementKind[] _kind = new ElementKind[InitialCapacity];

    /// <summary>The rectangle of each Element, in physical pixels.</summary>
    private Rect[] _bounds = new Rect[InitialCapacity];

    /// <summary>The fill color of each Box, and the text color of each Text.</summary>
    private Color[] _fill = new Color[InitialCapacity];

    /// <summary>The corner radius of each Box, in physical pixels.</summary>
    private float[] _cornerRadius = new float[InitialCapacity];

    /// <summary>The text of each Text.</summary>
    private string[] _content = new string[InitialCapacity];

    /// <summary>The font of each Text.</summary>
    private Font[] _font = new Font[InitialCapacity];

    /// <summary>The font face each Text's font was found as.</summary>
    private FontFace?[] _face = new FontFace?[InitialCapacity];

    /// <summary>The shaped glyphs of each Text, placed from a pen position and baseline of zero, at least <see cref="_glyphCount"/> long.</summary>
    private Glyph[][] _glyphs = new Glyph[InitialCapacity][];

    /// <summary>The number of shaped glyphs of each Text.</summary>
    private int[] _glyphCount = new int[InitialCapacity];

    /// <summary>Whether each Text must be shaped again before it is drawn.</summary>
    private bool[] _needsShaping = new bool[InitialCapacity];

    /// <summary>Gets the number of Elements.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the number of Boxes, which is the number of quads a frame draws.</summary>
    public int BoxCount { get; private set; }

    /// <summary>Gets the number of Texts, which is the number of Glyph Runs a frame draws.</summary>
    public int TextCount { get; private set; }

    /// <summary>Gets the number of shaped glyphs of every Text together.</summary>
    public int GlyphCount { get; private set; }

    /// <summary>Gets the number of Texts that must be shaped again before they are drawn.</summary>
    public int ChangedTextCount { get; private set; }

    /// <summary>Adds a Box.</summary>
    /// <param name="bounds">The rectangle, in physical pixels.</param>
    /// <param name="fill">The fill color.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels.</param>
    /// <returns>The ID of the new Element.</returns>
    public ElementId AddBox(Rect bounds, Color fill, float cornerRadius)
    {
        var index = Append(ElementKind.Box);
        _bounds[index] = bounds;
        _fill[index] = fill;
        _cornerRadius[index] = cornerRadius;
        BoxCount++;

        return new ElementId(index);
    }

    /// <summary>Adds a Text, which is shaped before it is first drawn.</summary>
    /// <param name="origin">The top-left corner of the line, in physical pixels.</param>
    /// <param name="content">The text.</param>
    /// <param name="font">The font.</param>
    /// <param name="face">The font face the font was found as.</param>
    /// <param name="color">The text color.</param>
    /// <returns>The ID of the new Element.</returns>
    public ElementId AddText(Point origin, string content, Font font, FontFace face, Color color)
    {
        var index = Append(ElementKind.Text);
        _bounds[index] = new Rect(origin.X, origin.Y, 0f, 0f);
        _fill[index] = color;
        _content[index] = content;
        _font[index] = font;
        _face[index] = face;
        _glyphs[index] = [];
        MarkForShaping(index);
        TextCount++;

        return new ElementId(index);
    }

    /// <summary>Gets a reference to the rectangle of an Element.</summary>
    /// <param name="id">The Element whose rectangle to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref Rect Bounds(ElementId id) => ref _bounds[id.Value];

    /// <summary>Gets a reference to the fill color of an Element.</summary>
    /// <param name="id">The Element whose fill to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref Color Fill(ElementId id) => ref _fill[id.Value];

    /// <summary>Gets a reference to the corner radius of an Element.</summary>
    /// <param name="id">The Element whose corner radius to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref float CornerRadius(ElementId id) => ref _cornerRadius[id.Value];

    /// <summary>Gets the text of a Text.</summary>
    /// <param name="id">The Text.</param>
    /// <returns>The text.</returns>
    public string Content(ElementId id) => _content[id.Value];

    /// <summary>Gets the font of a Text.</summary>
    /// <param name="id">The Text.</param>
    /// <returns>The font.</returns>
    public Font Font(ElementId id) => _font[id.Value];

    /// <summary>Gets whether a Text must be shaped again before it is drawn.</summary>
    /// <param name="id">The Text.</param>
    /// <returns><see langword="true"/> when its text or font changed since it was last shaped.</returns>
    public bool NeedsShaping(ElementId id) => _needsShaping[id.Value];

    /// <summary>Changes the text of a Text, which must then be shaped again.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="content">The new text.</param>
    public void SetContent(ElementId id, string content)
    {
        _content[id.Value] = content;
        MarkForShaping(id.Value);
    }

    /// <summary>Changes the font of a Text, which must then be shaped again.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="font">The new font.</param>
    /// <param name="face">The font face the new font was found as.</param>
    public void SetFont(ElementId id, Font font, FontFace face)
    {
        _font[id.Value] = font;
        _face[id.Value] = face;
        MarkForShaping(id.Value);
    }

    /// <summary>Shapes every Text whose text or font changed since it was last shaped.</summary>
    /// <param name="fonts">The shaper.</param>
    /// <returns>The number of Texts shaped.</returns>
    public int ShapeChangedTexts(IFontSystem fonts)
    {
        var shaped = 0;
        for (var i = 0; i < Count && ChangedTextCount > 0; i++)
        {
            if (!_needsShaping[i])
                continue;

            Shape(new ElementId(i), fonts);
            shaped++;
        }

        return shaped;
    }

    /// <summary>Shapes one Text, which allocates only when its glyphs outgrow the array they are kept in.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="fonts">The shaper.</param>
    public void Shape(ElementId id, IFontSystem fonts)
    {
        var index = id.Value;
        var face = _face[index]!;
        var size = _font[index].Size;
        var content = _content[index].AsSpan();

        var count = fonts.Shape(face, size, content, _glyphs[index], out var advance);
        if (count > _glyphs[index].Length)
        {
            _glyphs[index] = new Glyph[count];
            count = fonts.Shape(face, size, content, _glyphs[index], out advance);
        }

        GlyphCount += count - _glyphCount[index];
        _glyphCount[index] = count;
        if (_needsShaping[index])
            ChangedTextCount--;
        _needsShaping[index] = false;

        var scale = size / face.UnitsPerEm;
        ref var bounds = ref _bounds[index];
        bounds = bounds with { Width = advance, Height = (face.Ascender - face.Descender) * scale };
    }

    /// <summary>Writes the draw list of every Element, in ID order, which is back to front.</summary>
    /// <param name="quads">The quad destination, at least <see cref="BoxCount"/> long.</param>
    /// <param name="runs">The Glyph Run destination, at least <see cref="TextCount"/> long.</param>
    /// <param name="glyphs">The glyph destination, at least <see cref="GlyphCount"/> long.</param>
    /// <remarks>Every Text must be shaped.</remarks>
    public void WriteDrawList(Span<Quad> quads, Span<GlyphRun> runs, Span<Glyph> glyphs)
    {
        var quad = 0;
        var run = 0;
        var glyph = 0;
        for (var i = 0; i < Count; i++)
        {
            if (_kind[i] == ElementKind.Box)
            {
                quads[quad++] = new Quad(_bounds[i], _fill[i], _cornerRadius[i]);
                continue;
            }

            var face = _face[i]!;
            var size = _font[i].Size;
            var count = _glyphCount[i];
            var x = _bounds[i].X;
            var baseline = _bounds[i].Y + (face.Ascender * size / face.UnitsPerEm);
            var source = _glyphs[i].AsSpan(0, count);
            for (var g = 0; g < source.Length; g++)
                glyphs[glyph + g] = new Glyph(source[g].Id, x + source[g].X, baseline + source[g].Y);

            runs[run++] = new GlyphRun(face, size, _fill[i], quad, glyph, count);
            glyph += count;
        }
    }

    /// <summary>Marks a Text to be shaped again before it is drawn.</summary>
    /// <param name="index">The index of the Text.</param>
    private void MarkForShaping(int index)
    {
        if (!_needsShaping[index])
            ChangedTextCount++;

        _needsShaping[index] = true;
    }

    /// <summary>Appends an Element of a kind, growing the arrays when they are full.</summary>
    /// <param name="kind">The kind of the Element.</param>
    /// <returns>The index of the new Element.</returns>
    private int Append(ElementKind kind)
    {
        if (Count == _kind.Length)
            Grow();

        var index = Count++;
        _kind[index] = kind;

        return index;
    }

    /// <summary>Doubles the capacity of every array.</summary>
    private void Grow()
    {
        var capacity = _kind.Length * 2;
        Array.Resize(ref _kind, capacity);
        Array.Resize(ref _bounds, capacity);
        Array.Resize(ref _fill, capacity);
        Array.Resize(ref _cornerRadius, capacity);
        Array.Resize(ref _content, capacity);
        Array.Resize(ref _font, capacity);
        Array.Resize(ref _face, capacity);
        Array.Resize(ref _glyphs, capacity);
        Array.Resize(ref _glyphCount, capacity);
        Array.Resize(ref _needsShaping, capacity);
    }

    /// <summary>The kinds of Element the store holds.</summary>
    private enum ElementKind : byte
    {
        /// <summary>A filled rectangle with rounded corners.</summary>
        Box,

        /// <summary>One line of shaped text.</summary>
        Text,
    }
}
