using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;
using Gooey.Rendering;

namespace Gooey;

/// <summary>The shaped content of one Text, broken into lines at a width.</summary>
/// <remarks>
/// <para>
/// A Text that wraps is shaped one unit at a time, a unit being what lies between two places where a line may end, so
/// breaking it at another width shapes nothing. When the content changes, the units of its unchanged beginning are kept,
/// and so are the lines above the first line that can differ.
/// </para>
/// <para>
/// A line is placed from the left edge of the Text and from its top. The units of a right-to-left paragraph follow each
/// other from right to left; Gooey does not apply the Unicode bidirectional algorithm beyond that. Spaces that end a
/// line hang beyond it: they take no room, and a change to them alone redraws nothing.
/// </para>
/// <para>
/// The arrays only grow, so a Text allocates only when its content outgrows them.
/// </para>
/// </remarks>
internal sealed class ShapedText
{
    /// <summary>How far past its width a line may reach, which forgives the rounding of added advances.</summary>
    private const float Slack = 1f / 64f;

    /// <summary>The characters that end a line wherever they are, which are not shaped there.</summary>
    private const string LineBreakCharacters = "\r\n\v\f\u0085\u2028\u2029";

    /// <summary><see cref="LineBreakCharacters"/>, to search for.</summary>
    private static readonly SearchValues<char> _lineBreaks = SearchValues.Create(LineBreakCharacters);

    /// <summary>The characters a unit is shaped without, because a space stands for them.</summary>
    private static readonly SearchValues<char> _drawnAsSpace = SearchValues.Create("\t" + LineBreakCharacters);

    /// <summary>The units, in logical order.</summary>
    private readonly TextSegments _units = new();

    /// <summary>The units and grapheme clusters on the lines, in logical order.</summary>
    private Item[] _items = [];

    /// <summary>The number of items on the lines.</summary>
    private int _itemCount;

    /// <summary>The lines, from the top.</summary>
    private Line[] _lines = [];

    /// <summary>The lines in the last draw list.</summary>
    private DrawnLine[] _drawn = [];

    /// <summary>The number of lines in the last draw list.</summary>
    private int _drawnCount;

    /// <summary>Where characters drawn as spaces are replaced before shaping.</summary>
    private char[] _replaced = [];

    /// <summary>The content the units were shaped from, or <see langword="null"/> when they must all be shaped again.</summary>
    private string? _content;

    /// <summary>The font face the units were shaped with.</summary>
    private FontFace _face = null!;

    /// <summary>The em size the units were shaped at, in physical pixels.</summary>
    private float _size;

    /// <summary>Whether the content was shaped to wrap or to stay on one line.</summary>
    private TextWrapping _wrapping;

    /// <summary>The Strategy that ended the units.</summary>
    private ILineBreaker _breaker = null!;

    /// <summary>The first unit that changed since the lines were broken, or <see cref="int.MaxValue"/> when the lines hold.</summary>
    private int _firstChanged;

    /// <summary>The width the lines were broken at, infinite when the width broke none of them.</summary>
    private float _wrapWidth = float.PositiveInfinity;

    /// <summary>The size of the lines.</summary>
    private LayoutSize _wrapped;

    /// <summary>Gets the size of the content when no width breaks it, the spaces that end its lines included.</summary>
    public LayoutSize Natural { get; private set; }

    /// <summary>Gets the width of the widest unit without the spaces that end it, which is the longest word of content that wraps.</summary>
    public float LongestWord { get; private set; }

    /// <summary>Gets or sets whether a layout asked for a size that new content of the same <see cref="Natural"/> size can change: at a narrower width, or the smallest one.</summary>
    public bool WasAskedNarrow { get; set; }

    /// <summary>Gets the number of lines.</summary>
    public int LineCount { get; private set; }

    /// <summary>Gets the number of glyphs of the lines.</summary>
    public int GlyphCount { get; private set; }

    /// <summary>Gets the number of Glyph Runs of the lines, which is at least one even for a Text that draws no glyph.</summary>
    public int GlyphRunCount => Math.Max(_lineRuns, 1);

    /// <summary>Gets whether the lines were broken again since they were last written into a draw list.</summary>
    public bool HasNewLines { get; private set; }

    /// <summary>The number of Glyph Runs of every line together.</summary>
    private int _lineRuns;

    /// <summary>Has every unit shaped again, as after a change of the fonts or of the line breaker.</summary>
    public void Reset() => _content = null;

    /// <summary>Forgets the content and the lines, so the arrays can serve another Text.</summary>
    public void Clear()
    {
        _content = null;
        _units.Truncate(0);
        _itemCount = 0;
        LineCount = 0;
        GlyphCount = 0;
        _lineRuns = 0;
        _drawnCount = 0;
        _wrapWidth = float.PositiveInfinity;
        _firstChanged = 0;
        WasAskedNarrow = false;
    }

    /// <summary>Shapes what changed of the content. The lines must be broken again afterwards with <see cref="Wrap"/>.</summary>
    /// <param name="shaper">The shaper.</param>
    /// <param name="face">The font face of the Text.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="content">The content.</param>
    /// <param name="wrapping">Whether the content wraps.</param>
    /// <exception cref="InvalidOperationException">The line breaker named a place that is not after the one it was asked about, or past the end of the text.</exception>
    public void Shape(TextShaper shaper, FontFace face, float size, string content, TextWrapping wrapping)
    {
        var breaker = shaper.LineBreaker;
        var old = _content;
        var isNew = old is null || !ReferenceEquals(face, _face) || size != _size || wrapping != _wrapping || !ReferenceEquals(breaker, _breaker);
        var unchanged = isNew ? 0 : old.AsSpan().CommonPrefixLength(content);
        if (!isNew && unchanged == content.Length && unchanged == old!.Length)
            return;

        // A shaping that throws leaves units of both contents behind, so the next one starts over.
        _content = null;
        _face = face;
        _size = size;
        _wrapping = wrapping;
        _breaker = breaker;
        if (isNew)
        {
            _units.Truncate(0);
            _wrapWidth = float.PositiveInfinity;
            _firstChanged = 0;
        }

        if (wrapping == TextWrapping.SingleLine)
        {
            _units.Truncate(0);
            _firstChanged = 0;
            Append(_units, shaper, content, 0, content.Length, false, TextShaper.IsRightToLeft(content));
        }
        else
        {
            ShapeUnits(shaper, content, unchanged);
        }

        _content = content;
        Natural = Measure();
    }

    /// <summary>Breaks the content into lines at a width, keeping the lines that cannot differ from those it has.</summary>
    /// <param name="shaper">The shaper, which shapes the grapheme clusters of a word that is too wide for a line.</param>
    /// <param name="width">The width, in physical pixels, which may be infinite.</param>
    /// <returns>The width of the longest line and the height of the lines together.</returns>
    public LayoutSize Wrap(TextShaper shaper, float width)
    {
        var limit = _wrapping == TextWrapping.SingleLine || width + Slack >= Natural.Width ? float.PositiveInfinity : width;
        if (limit == _wrapWidth && _firstChanged == int.MaxValue)
            return _wrapped;

        // A line stands as long as the unit that did not fit on it, the first of the next line, is as it was.
        var keep = 0;
        if (limit == _wrapWidth)
        {
            while (keep + 1 < LineCount && _lines[keep + 1].ItemCount > 0 && _items[_lines[keep + 1].FirstItem].Unit < _firstChanged)
                keep++;
        }

        var unit = 0;
        var atom = -1;
        var first = 0;
        if (keep > 0)
        {
            first = _lines[keep].FirstItem;
            (unit, atom) = _items[first];
        }

        for (var i = keep; i < LineCount; i++)
        {
            GlyphCount -= _lines[i].GlyphCount;
            _lineRuns -= _lines[i].RunCount;
        }

        LineCount = keep;
        _itemCount = first;
        _wrapWidth = limit;
        Break(shaper, unit, atom, limit);
        _firstChanged = int.MaxValue;
        HasNewLines = true;

        var longest = 0f;
        for (var i = 0; i < LineCount; i++)
            longest = Math.Max(longest, _lines[i].Width);

        _wrapped = new LayoutSize(longest, _lines[LineCount - 1].Top + _lines[LineCount - 1].Height);

        return _wrapped;
    }

    /// <summary>Adds to Damage the pixels that differ from the last draw list, and remembers where each line is drawn.</summary>
    /// <param name="x">The left edge of the Text, in the window.</param>
    /// <param name="y">The top edge of the Text, in the window.</param>
    /// <param name="redrawAll">Whether every line is redrawn, as for a new color or place.</param>
    /// <param name="covered">The pixels the Text covered in the last draw list.</param>
    /// <param name="damage">The Damage.</param>
    /// <returns>The pixels the Text covers now.</returns>
    public PixelRect Redamage(float x, float y, bool redrawAll, PixelRect covered, DamageRegions damage)
    {
        if (!redrawAll && !HasNewLines)
            return covered;

        if (_drawn.Length < LineCount)
            Array.Resize(ref _drawn, Math.Max(LineCount, _drawn.Length * 2));

        var all = default(PixelRect);
        for (var i = 0; i < LineCount; i++)
        {
            ref readonly var line = ref _lines[i];
            var baseline = y + line.Top + line.Ascent;
            var ink = line.Ink;

            // Rasterizing snaps a glyph to the pixel grid and antialiases around its outline, which stays within two pixels.
            var coverage = ink.Width <= 0f || ink.Height <= 0f ? default : PixelRect.Covering(ink with { X = x + ink.X, Y = baseline + ink.Y }, 2);
            var now = new DrawnLine(line.Hash, x, baseline, coverage);
            if (!redrawAll && (i >= _drawnCount || _drawn[i] != now))
            {
                if (i < _drawnCount)
                    damage.Add(_drawn[i].Coverage);

                damage.Add(coverage);
            }

            _drawn[i] = now;
            all = all.Union(coverage);
        }

        if (redrawAll)
        {
            damage.Add(covered);
            damage.Add(all);
        }
        else
        {
            for (var i = LineCount; i < _drawnCount; i++)
                damage.Add(_drawn[i].Coverage);
        }

        _drawnCount = LineCount;
        HasNewLines = false;

        return all;
    }

    /// <summary>Writes the glyphs of the lines and one Glyph Run for each line and face, after <see cref="Redamage"/>.</summary>
    /// <param name="x">The left edge of the Text, in the window.</param>
    /// <param name="y">The top edge of the Text, in the window.</param>
    /// <param name="color">The text color.</param>
    /// <param name="quad">The number of quads drawn before the Text.</param>
    /// <param name="runs">The Glyph Run destination.</param>
    /// <param name="run">The index of the next Glyph Run, which is advanced.</param>
    /// <param name="glyphs">The glyph destination.</param>
    /// <param name="glyph">The index of the next glyph, which is advanced.</param>
    /// <param name="clip">The number of the clip region the runs are drawn through, or <c>0</c> for none.</param>
    public void Write(float x, float y, Color color, int quad, Span<GlyphRun> runs, ref int run, Span<Glyph> glyphs, ref int glyph, int clip = 0)
    {
        if (_lineRuns == 0)
        {
            runs[run++] = new GlyphRun(_face, _size, color, quad, glyph, 0, default, clip);
            return;
        }

        for (var i = 0; i < LineCount; i++)
        {
            ref readonly var line = ref _lines[i];
            var baseline = y + line.Top + line.Ascent;
            var covered = _drawn[i].Coverage;
            var pen = line.Shift;
            FontFace? face = null;
            var start = glyph;
            for (var position = 0; position < line.ItemCount; position++)
            {
                var list = Resolve(VisualItem(line, position), out var index);
                ref readonly var segment = ref list.Items[index];
                var source = segment.GlyphStart;
                foreach (var faceRun in list.Runs.AsSpan(segment.RunStart, segment.RunCount))
                {
                    if (!ReferenceEquals(face, faceRun.Face))
                    {
                        if (face is not null)
                            runs[run++] = new GlyphRun(face, _size, color, quad, start, glyph - start, covered, clip);

                        face = faceRun.Face;
                        start = glyph;
                    }

                    foreach (var shaped in list.Glyphs.AsSpan(source, faceRun.Count))
                        glyphs[glyph++] = new Glyph(shaped.Id, x + (pen + shaped.X), baseline + shaped.Y);

                    source += faceRun.Count;
                }

                pen += segment.Advance;
            }

            if (face is not null)
                runs[run++] = new GlyphRun(face, _size, color, quad, start, glyph - start, covered, clip);
        }
    }

    /// <summary>Shapes the units of content that wraps, keeping those of its unchanged beginning.</summary>
    /// <param name="shaper">The shaper.</param>
    /// <param name="content">The content.</param>
    /// <param name="unchanged">The number of UTF-16 code units at the start that are as they were.</param>
    private void ShapeUnits(TextShaper shaper, string content, int unchanged)
    {
        var keep = 0;
        if (unchanged > 0)
        {
            // The two code units before the change are looked at again, as they can join a grapheme cluster with it.
            var stable = Math.Min(Math.Clamp(_breaker.GetStableLength(content, unchanged), 0, unchanged), unchanged - 2);
            while (keep < _units.Count && _units.Items[keep].End <= stable)
                keep++;

            // A paragraph that had no letter yet may turn out to be written the other way.
            if (keep > 0 && !_units.Items[keep - 1].IsMandatory)
            {
                var start = keep - 1;
                while (start > 0 && !_units.Items[start - 1].IsMandatory)
                    start--;

                if (!HasLetter(content.AsSpan(_units.Items[start].Start.._units.Items[keep - 1].End)))
                    keep = start;
            }
        }

        var count = keep;
        var at = keep == 0 ? 0 : _units.Items[keep - 1].End;
        var isRightToLeft = keep > 0 && !_units.Items[keep - 1].IsMandatory ? _units.Items[keep - 1].IsParagraphRightToLeft : IsParagraphRightToLeft(content, at);
        var isKeeping = true;
        while (at < content.Length)
        {
            var end = FindUnitEnd(content, at, out var isMandatory);
            ref readonly var old = ref count < _units.Count ? ref _units.Items[count] : ref Unsafe.NullRef<TextSegment>();
            if (isKeeping && count < _units.Count && old.Start == at && old.End == end && end <= unchanged && old.IsMandatory == isMandatory && old.IsParagraphRightToLeft == isRightToLeft)
            {
                count++;
            }
            else
            {
                TextSegments? atoms = null;
                if (isKeeping)
                {
                    // A growing word keeps the grapheme clusters it had, but for the last, which held what ended it.
                    if (count < _units.Count && old.Start == at && old.IsParagraphRightToLeft == isRightToLeft && old.Atoms is { Count: > 0 } had)
                    {
                        var kept = 0;
                        while (kept < had.Count - 1 && had.Items[kept].End <= unchanged - 2)
                            kept++;

                        had.Truncate(kept);
                        atoms = had;
                    }

                    _units.Truncate(count);
                    _firstChanged = Math.Min(_firstChanged, count);
                    isKeeping = false;
                }

                Append(_units, shaper, content, at, end, isMandatory, isRightToLeft);
                _units.Items[count++].Atoms = atoms;
            }

            at = end;
            if (isMandatory)
                isRightToLeft = IsParagraphRightToLeft(content, at);
        }

        if (isKeeping)
        {
            _units.Truncate(count);
            _firstChanged = Math.Min(_firstChanged, count);
        }
    }

    /// <summary>Finds where the unit that starts at a place ends: the next place the line breaker names that lies between two grapheme clusters.</summary>
    /// <param name="content">The content.</param>
    /// <param name="start">The start of the unit.</param>
    /// <param name="isMandatory">Whether a line must end there.</param>
    /// <returns>The end of the unit.</returns>
    /// <exception cref="InvalidOperationException">The line breaker named a place that is not after the one it was asked about, or past the end of the text.</exception>
    private int FindUnitEnd(string content, int start, out bool isMandatory)
    {
        var cluster = start;
        var at = start;
        while (true)
        {
            var found = _breaker.FindNextBreak(content, at);
            if (found.Index <= at || found.Index > content.Length)
                throw new InvalidOperationException($"The line breaker {_breaker.GetType().Name} named the place {found.Index}, which is not after {at} within a text of {content.Length}.");

            while (cluster < found.Index)
                cluster += StringInfo.GetNextTextElementLength(content.AsSpan(cluster));

            if (cluster == found.Index)
            {
                isMandatory = found.IsMandatory;

                return found.Index;
            }

            at = found.Index;
            if (at == content.Length)
            {
                isMandatory = found.IsMandatory;

                return at;
            }
        }
    }

    /// <summary>Shapes a stretch of the content and appends it to a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="shaper">The shaper.</param>
    /// <param name="content">The content.</param>
    /// <param name="start">The start of the stretch.</param>
    /// <param name="end">The end of the stretch.</param>
    /// <param name="isMandatory">Whether a line must end after the stretch, whose line break characters are then not shaped.</param>
    /// <param name="isParagraphRightToLeft">Whether its paragraph is written from right to left.</param>
    private void Append(TextSegments list, TextShaper shaper, string content, int start, int end, bool isMandatory, bool isParagraphRightToLeft)
    {
        var text = content.AsSpan(start..end);
        if (isMandatory)
            text = text.TrimEnd(LineBreakCharacters);

        if (text.ContainsAny(_drawnAsSpace))
            text = ReplaceWithSpaces(text);

        var segment = new TextSegment
        {
            Start = start,
            End = end,
            IsMandatory = isMandatory,
            IsParagraphRightToLeft = isParagraphRightToLeft,
            GlyphStart = list.GlyphCount,
            RunStart = list.RunCount,
            Ascent = _face.Ascender * _size / _face.UnitsPerEm,
            Descent = -_face.Descender * _size / _face.UnitsPerEm,
        };
        if (text.Length > 0)
        {
            var line = shaper.Shape(_face, _size, text, ref list.Glyphs, list.GlyphCount, ref list.Runs, list.RunCount);
            segment.GlyphCount = line.GlyphCount;
            segment.RunCount = line.RunCount;
            segment.Advance = line.Advance;
            segment.Ascent = line.Ascent;
            segment.Descent = line.Height - line.Ascent;
            segment.Ink = line.Ink;
            if (_wrapping == TextWrapping.Wrap)
                Hang(ref segment, list.Glyphs.AsSpan(segment.GlyphStart, segment.GlyphCount), text);
        }

        list.Add(segment);
    }

    /// <summary>Measures the spaces that end a segment, and moves them to the side where the lines of its paragraph end.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="glyphs">Its glyphs.</param>
    /// <param name="text">The text it was shaped from.</param>
    private static void Hang(ref TextSegment segment, Span<Glyph> glyphs, ReadOnlySpan<char> text)
    {
        var spaces = Math.Min(text.Length - text.TrimEnd(' ').Length, glyphs.Length);
        if (spaces == 0)
            return;

        // The glyphs are in the order they are seen, so the spaces that end right-to-left text come first.
        var isRightToLeft = TextShaper.IsRightToLeft(text);
        segment.HangCount = spaces;
        segment.HangStart = isRightToLeft ? 0 : glyphs.Length - spaces;
        segment.Hang = !isRightToLeft ? segment.Advance - glyphs[segment.HangStart].X
            : spaces < glyphs.Length ? glyphs[spaces].X
            : segment.Advance;
        if (isRightToLeft == segment.IsParagraphRightToLeft)
            return;

        var word = isRightToLeft ? -segment.Hang : segment.Hang;
        var space = isRightToLeft ? segment.Visible : -segment.Visible;
        for (var i = 0; i < glyphs.Length; i++)
        {
            var isSpace = i >= segment.HangStart && i < segment.HangStart + spaces;
            glyphs[i] = glyphs[i] with { X = glyphs[i].X + (isSpace ? space : word) };
        }

        segment.Ink = segment.Ink with { X = segment.Ink.X + word };
    }

    /// <summary>Copies text with each tab and line break, a carriage return with its line feed counting as one, replaced by a space.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The copy, which holds until the next one is made.</returns>
    private ReadOnlySpan<char> ReplaceWithSpaces(ReadOnlySpan<char> text)
    {
        if (_replaced.Length < text.Length)
            _replaced = new char[Math.Max(text.Length, _replaced.Length * 2)];

        var length = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                continue;

            _replaced[length++] = _drawnAsSpace.Contains(text[i]) ? ' ' : text[i];
        }

        return _replaced.AsSpan(0, length);
    }

    /// <summary>Measures the content when no width breaks it.</summary>
    /// <returns>The width of its longest paragraph and the height of its paragraphs together.</returns>
    private LayoutSize Measure()
    {
        var longest = 0f;
        var top = 0f;
        var width = 0f;
        var (ascent, descent) = FaceMetrics();
        var count = _units.Count;
        LongestWord = 0f;
        for (var i = 0; i < count; i++)
        {
            ref readonly var unit = ref _units.Items[i];
            LongestWord = Math.Max(LongestWord, unit.Visible);
            width += unit.Advance;
            ascent = Math.Max(ascent, unit.Ascent);
            descent = Math.Max(descent, unit.Descent);
            if (!unit.IsMandatory && i < count - 1)
                continue;

            longest = Math.Max(longest, width);
            if (i == count - 1 && !unit.IsMandatory)
                return new LayoutSize(longest, top + ascent + descent);

            top += MathF.Ceiling(ascent + descent);
            width = 0f;
            (ascent, descent) = FaceMetrics();
        }

        return new LayoutSize(longest, top + ascent + descent);
    }

    /// <summary>Gets the room a line of the font of the Text takes.</summary>
    /// <returns>The distances from the baseline to the top and to the bottom.</returns>
    private (float Ascent, float Descent) FaceMetrics() => (_face.Ascender * _size / _face.UnitsPerEm, -_face.Descender * _size / _face.UnitsPerEm);

    /// <summary>Appends lines from a unit on.</summary>
    /// <param name="shaper">The shaper.</param>
    /// <param name="unit">The unit that starts the next line.</param>
    /// <param name="atom">The grapheme cluster of the unit that starts the line, or <c>-1</c> when the whole unit does.</param>
    /// <param name="limit">The width a line may take.</param>
    private void Break(TextShaper shaper, int unit, int atom, float limit)
    {
        var first = _itemCount;
        var pen = 0f;
        while (unit < _units.Count)
        {
            var isEmpty = _itemCount == first;
            var list = Resolve(new Item(unit, atom), out var index);
            ref readonly var segment = ref list.Items[index];
            if (pen + segment.Visible > limit + Slack)
            {
                if (!isEmpty)
                {
                    CloseLine(first, limit, false);
                    first = _itemCount;
                    pen = 0f;
                    continue;
                }

                if (atom < 0 && CanSplit(_units.Items[unit]))
                {
                    ShapeAtoms(shaper, unit);
                    atom = 0;
                    continue;
                }
            }

            if (_itemCount == _items.Length)
                Array.Resize(ref _items, Math.Max(_itemCount * 2, 1));

            _items[_itemCount++] = new Item(unit, atom);
            pen += segment.Advance;
            if (atom >= 0 && ++atom < _units.Items[unit].Atoms!.Count)
                continue;

            atom = -1;
            if (_units.Items[unit++].IsMandatory)
            {
                CloseLine(first, limit, true);
                first = _itemCount;
                pen = 0f;
            }
        }

        // Content that is empty, or that ends in a line break, ends in an empty line.
        if (_itemCount > first || _units.Count == 0 || _units.Items[_units.Count - 1].IsMandatory)
            CloseLine(first, limit, true);
    }

    /// <summary>Gets whether a unit holds more than one grapheme cluster before the spaces that end it.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns><see langword="true"/> when the unit can be broken.</returns>
    private bool CanSplit(in TextSegment unit)
    {
        var word = Word(unit);

        return word.Length > 0 && StringInfo.GetNextTextElementLength(word) < word.Length;
    }

    /// <summary>Gets a unit without the line break characters and spaces that end it.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns>The text.</returns>
    private ReadOnlySpan<char> Word(in TextSegment unit)
    {
        var text = _content.AsSpan(unit.Start..unit.End);
        if (unit.IsMandatory)
            text = text.TrimEnd(LineBreakCharacters);

        return text.TrimEnd(" \t");
    }

    /// <summary>Shapes the grapheme clusters of a unit that have not been shaped, the last together with what ends the unit.</summary>
    /// <param name="shaper">The shaper.</param>
    /// <param name="index">The index of the unit.</param>
    private void ShapeAtoms(TextShaper shaper, int index)
    {
        ref var unit = ref _units.Items[index];
        var atoms = unit.Atoms ??= new TextSegments();
        var wordEnd = unit.Start + Word(unit).Length;
        for (var at = atoms.Count == 0 ? unit.Start : atoms.Items[atoms.Count - 1].End; at < unit.End;)
        {
            var end = at + StringInfo.GetNextTextElementLength(_content.AsSpan(at));
            var isLast = end >= wordEnd;
            if (isLast)
                end = unit.End;

            Append(atoms, shaper, _content!, at, end, isLast && unit.IsMandatory, unit.IsParagraphRightToLeft);
            at = end;
        }
    }

    /// <summary>Ends a line with the items from one on, and measures it.</summary>
    /// <param name="first">The index of the first item.</param>
    /// <param name="limit">The width the line may take.</param>
    /// <param name="endsParagraph">Whether no line of the same paragraph follows.</param>
    private void CloseLine(int first, float limit, bool endsParagraph)
    {
        var line = new Line { FirstItem = first, ItemCount = _itemCount - first };
        var advance = 0f;
        var hang = 0f;
        var isRightToLeft = false;
        var (ascent, descent) = FaceMetrics();
        for (var i = first; i < _itemCount; i++)
        {
            var list = Resolve(_items[i], out var index);
            ref readonly var segment = ref list.Items[index];
            advance += segment.Advance;
            hang = segment.Hang;
            isRightToLeft = segment.IsParagraphRightToLeft;
            ascent = Math.Max(ascent, segment.Ascent);
            descent = Math.Max(descent, segment.Descent);
        }

        // The spaces that end the last line of a paragraph count as far as there is room for them.
        line.Width = endsParagraph ? Math.Min(advance, Math.Max(advance - hang, limit)) : advance - hang;
        line.Shift = isRightToLeft ? line.Width - advance : 0f;
        line.Ascent = ascent;
        line.Height = ascent + descent;
        if (LineCount > 0)
            line.Top = _lines[LineCount - 1].Top + MathF.Ceiling(_lines[LineCount - 1].Height);

        Examine(ref line);
        if (LineCount == _lines.Length)
            Array.Resize(ref _lines, Math.Max(LineCount * 2, 1));

        _lines[LineCount++] = line;
        GlyphCount += line.GlyphCount;
        _lineRuns += line.RunCount;
    }

    /// <summary>Counts the glyphs and Glyph Runs of a line, finds its ink, and sums up what it looks like.</summary>
    /// <param name="line">The line, whose items and shift are set.</param>
    private void Examine(ref Line line)
    {
        const ulong Prime = 1099511628211;

        var hash = (14695981039346656037UL ^ (uint)BitConverter.SingleToInt32Bits(_size)) * Prime;
        var pen = line.Shift;
        FontFace? face = null;
        var left = float.PositiveInfinity;
        var top = float.PositiveInfinity;
        var right = float.NegativeInfinity;
        var bottom = float.NegativeInfinity;
        for (var position = 0; position < line.ItemCount; position++)
        {
            var list = Resolve(VisualItem(line, position), out var index);
            ref readonly var segment = ref list.Items[index];
            var offset = 0;
            foreach (var faceRun in list.Runs.AsSpan(segment.RunStart, segment.RunCount))
            {
                if (!ReferenceEquals(face, faceRun.Face))
                {
                    face = faceRun.Face;
                    line.RunCount++;
                }

                foreach (var glyph in list.Glyphs.AsSpan(segment.GlyphStart + offset, faceRun.Count))
                {
                    // Spaces that hang have no ink, so they are no part of what the line looks like.
                    if (offset < segment.HangStart || offset >= segment.HangStart + segment.HangCount)
                    {
                        hash = (hash ^ (uint)RuntimeHelpers.GetHashCode(face)) * Prime;
                        hash = (hash ^ glyph.Id) * Prime;
                        hash = (hash ^ (uint)BitConverter.SingleToInt32Bits(pen + glyph.X)) * Prime;
                        hash = (hash ^ (uint)BitConverter.SingleToInt32Bits(glyph.Y)) * Prime;
                    }

                    offset++;
                }
            }

            var ink = segment.Ink;
            if (ink.Width > 0f && ink.Height > 0f)
            {
                left = Math.Min(left, pen + ink.X);
                top = Math.Min(top, ink.Y);
                right = Math.Max(right, pen + ink.X + ink.Width);
                bottom = Math.Max(bottom, ink.Y + ink.Height);
            }

            line.GlyphCount += segment.GlyphCount;
            pen += segment.Advance;
        }

        line.Ink = left > right ? default : new Rect(left, top, right - left, bottom - top);
        line.Hash = hash;
    }

    /// <summary>Gets the item at a position of a line, counted from its left.</summary>
    /// <param name="line">The line.</param>
    /// <param name="position">The position.</param>
    /// <returns>The item.</returns>
    private Item VisualItem(in Line line, int position)
    {
        var first = _items[line.FirstItem];

        return _items[line.FirstItem + (_units.Items[first.Unit].IsParagraphRightToLeft ? line.ItemCount - 1 - position : position)];
    }

    /// <summary>Gets where the segment of an item is kept.</summary>
    /// <param name="item">The item.</param>
    /// <param name="index">The index of the segment in the list.</param>
    /// <returns>The list: the units, or the grapheme clusters of one.</returns>
    private TextSegments Resolve(Item item, out int index)
    {
        if (item.Atom < 0)
        {
            index = item.Unit;

            return _units;
        }

        index = item.Atom;

        return _units.Items[item.Unit].Atoms!;
    }

    /// <summary>Gets whether text holds a letter, which decides the direction of its paragraph.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool HasLetter(ReadOnlySpan<char> text)
    {
        foreach (var rune in text.EnumerateRunes())
        {
            if (System.Text.Rune.IsLetter(rune))
                return true;
        }

        return false;
    }

    /// <summary>Gets whether the paragraph that starts at a place is written from right to left.</summary>
    /// <param name="content">The content.</param>
    /// <param name="start">The start of the paragraph.</param>
    /// <returns><see langword="true"/> when its first letter belongs to a right-to-left script.</returns>
    private static bool IsParagraphRightToLeft(string content, int start)
    {
        var rest = content.AsSpan(start);
        var end = rest.IndexOfAny(_lineBreaks);

        return TextShaper.IsRightToLeft(end < 0 ? rest : rest[..end]);
    }

    /// <summary>A unit, or one grapheme cluster of it, on a line.</summary>
    /// <param name="Unit">The index of the unit.</param>
    /// <param name="Atom">The index of the grapheme cluster, or <c>-1</c> for the whole unit.</param>
    private readonly record struct Item(int Unit, int Atom);

    /// <summary>Where a line was in a draw list.</summary>
    /// <param name="Hash">What the line looked like.</param>
    /// <param name="X">The left edge of the Text, in the window.</param>
    /// <param name="Baseline">The baseline, in the window.</param>
    /// <param name="Coverage">The pixels the line covered.</param>
    private readonly record struct DrawnLine(ulong Hash, float X, float Baseline, PixelRect Coverage);

    /// <summary>One line.</summary>
    private struct Line
    {
        /// <summary>The index of the first item, in logical order.</summary>
        public int FirstItem;

        /// <summary>The number of items.</summary>
        public int ItemCount;

        /// <summary>The width the line takes.</summary>
        public float Width;

        /// <summary>The pen position of the leftmost item, which is negative when spaces hang to the left.</summary>
        public float Shift;

        /// <summary>The distance from the top of the Text to the top of the line.</summary>
        public float Top;

        /// <summary>The distance from the top of the line to its baseline.</summary>
        public float Ascent;

        /// <summary>The height, from the tallest ascender to the deepest descender on the line.</summary>
        public float Height;

        /// <summary>The number of glyphs.</summary>
        public int GlyphCount;

        /// <summary>The number of Glyph Runs.</summary>
        public int RunCount;

        /// <summary>A rectangle that holds the ink, from the left edge of the Text and the baseline.</summary>
        public Rect Ink;

        /// <summary>A sum of the faces, glyphs and positions the line draws.</summary>
        public ulong Hash;
    }
}
