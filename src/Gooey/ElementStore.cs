using Gooey.Rendering;

namespace Gooey;

/// <summary>The Elements of one window, stored as structs in contiguous arrays and addressed by integer ID (ADR-0003).</summary>
/// <remarks>
/// <para>
/// Each column of Element data is its own array, indexed by Element ID, so a frame walks dense memory and allocates
/// nothing. The arrays double in size when they are full, which allocates only while Elements are added.
/// </para>
/// <para>
/// The Elements form a tree linked through index columns. Index <see cref="None"/> is the root, which stands for the
/// window and so is never a child or a sibling; that lets the same index mean "no Element" in every link. A removed
/// Element's index goes on a free list and is used again with the next generation.
/// </para>
/// <para>
/// The position in the bounds of an Element is measured from the top-left corner of its parent, and that of a child of
/// the root from the client area. Writing the draw list walks parents before children, so it places each Element in the
/// window by adding its position to where its parent is. An Element found somewhere else than in the draw list before
/// is redrawn, so moving a parent needs no walk over its subtree of its own.
/// </para>
/// <para>
/// The bounds say where an Element is. The rectangle the app gave it is kept apart, and the two differ where the layout
/// of its parent places it, or where it takes its size from what it holds.
/// </para>
/// <para>
/// A Box uses the bounds, fill and corner radius columns, and an Image the bounds, corner radius and picture columns.
/// A Text uses the bounds, whose position is its origin and whose size is that of its content or what a layout
/// gives it, the fill as its color, and the text columns. A Group draws nothing, and its bounds place its children. A
/// Text is one Glyph Run for each of its lines and each face on that line, and at least one.
/// </para>
/// <para>
/// A change marks its Element, and writing the draw list adds to <see cref="Damage"/> the pixels each marked Element
/// covered in the draw list before and covers now. Removing an Element adds the pixels it covered at once.
/// </para>
/// </remarks>
internal sealed partial class ElementStore
{
    /// <summary>The number of Elements the arrays hold before they first grow.</summary>
    private const int InitialCapacity = 16;

    /// <summary>The link that names no Element, which is also the index of the root.</summary>
    private const int None = 0;

    /// <summary>The generation of each index, raised when its Element is removed.</summary>
    private int[] _generation = new int[InitialCapacity];

    /// <summary>The parent of each Element.</summary>
    private int[] _parent = new int[InitialCapacity];

    /// <summary>The first child of each Element.</summary>
    private int[] _firstChild = new int[InitialCapacity];

    /// <summary>The last child of each Element.</summary>
    private int[] _lastChild = new int[InitialCapacity];

    /// <summary>The sibling before each Element.</summary>
    private int[] _previousSibling = new int[InitialCapacity];

    /// <summary>The sibling after each Element, and the next free index of each free index.</summary>
    private int[] _nextSibling = new int[InitialCapacity];

    /// <summary>The setup of the Component each Element was returned by, if unmounting it has anything to do.</summary>
    private ComponentSetup?[] _setup = new ComponentSetup?[InitialCapacity];

    /// <summary>The number of Elements with a setup.</summary>
    private int _setupCount;

    /// <summary>The latest Binding of each Element, linked to the ones made before it.</summary>
    private Binding?[] _binding = new Binding?[InitialCapacity];

    /// <summary>The first index on the free list.</summary>
    private int _firstFree;

    /// <summary>The number of indices ever used, the root included.</summary>
    private int _used = 1;

    /// <summary>The kind of each Element.</summary>
    private ElementKind[] _kind = new ElementKind[InitialCapacity];

    /// <summary>The rectangle of each Element, in physical pixels, placed from the top-left corner of its parent.</summary>
    private Rect[] _bounds = new Rect[InitialCapacity];

    /// <summary>Where each Element was within the window in the last draw list. That of the root stays at zero.</summary>
    private WindowOrigin[] _origin = new WindowOrigin[InitialCapacity];

    /// <summary>The size of each Element in the last draw list.</summary>
    private LayoutSize[] _drawnSize = new LayoutSize[InitialCapacity];

    /// <summary>The fill color of each Box, and the text color of each Text.</summary>
    private Color[] _fill = new Color[InitialCapacity];

    /// <summary>The corner radius of each Box and Image, in physical pixels.</summary>
    private float[] _cornerRadius = new float[InitialCapacity];

    /// <summary>The text of each Text.</summary>
    private string[] _content = new string[InitialCapacity];

    /// <summary>The font of each Text.</summary>
    private Font[] _font = new Font[InitialCapacity];

    /// <summary>The font face each Text's font was found as.</summary>
    private FontFace?[] _face = new FontFace?[InitialCapacity];

    /// <summary>Whether each Text wraps or stays on one line.</summary>
    private TextWrapping[] _wrapping = new TextWrapping[InitialCapacity];

    /// <summary>The shaped units and lines of each Text. A removed Text leaves its own for the next Text at the same index.</summary>
    private ShapedText[] _shaped = new ShapedText[InitialCapacity];

    /// <summary>The number of glyphs of each Text that <see cref="GlyphCount"/> counts.</summary>
    private int[] _glyphCount = new int[InitialCapacity];

    /// <summary>The number of Glyph Runs of each Text that <see cref="GlyphRunCount"/> counts.</summary>
    private int[] _runCount = new int[InitialCapacity];

    /// <summary>Whether each Text must be shaped again before it is drawn.</summary>
    private bool[] _needsShaping = new bool[InitialCapacity];

    /// <summary>The pixels each Element covered in the last draw list, empty for an Element never written into one.</summary>
    private PixelRect[] _covered = new PixelRect[InitialCapacity];

    /// <summary>Whether each Element changed since the last draw list.</summary>
    private bool[] _damaged = new bool[InitialCapacity];

    /// <summary>Gets or sets the Damage gathered since the last frame.</summary>
    public DamageRegions Damage { get; set; } = new();

    /// <summary>Gets the number of Boxes, which is the number of quads a frame draws.</summary>
    public int BoxCount { get; private set; }

    /// <summary>Gets the number of Texts.</summary>
    public int TextCount { get; private set; }

    /// <summary>Gets the number of Glyph Runs a frame draws, after <see cref="WrapTexts"/>.</summary>
    public int GlyphRunCount { get; private set; }

    /// <summary>Gets the number of glyphs of every Text together, after <see cref="WrapTexts"/>.</summary>
    public int GlyphCount { get; private set; }

    /// <summary>Gets the number of Texts that must be shaped again before they are drawn.</summary>
    public int ChangedTextCount { get; private set; }

    /// <summary>Adds a Box as the last child of a parent.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="bounds">The rectangle, in physical pixels from the top-left corner of the parent.</param>
    /// <param name="fill">The fill color.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels.</param>
    /// <returns>The ID of the new Element.</returns>
    /// <exception cref="InvalidOperationException">The parent was removed.</exception>
    public ElementId AddBox(ElementId parent, Rect bounds, Color fill, float cornerRadius)
    {
        var index = Append(parent, ElementKind.Box);
        Place(index, bounds);
        _fill[index] = fill;
        _cornerRadius[index] = cornerRadius;
        BoxCount++;

        return new ElementId(index, _generation[index]);
    }

    /// <summary>Adds a Text as the last child of a parent; it is shaped before it is first drawn.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="origin">The top-left corner of the Text, in physical pixels from the top-left corner of the parent.</param>
    /// <param name="content">The text.</param>
    /// <param name="font">The font.</param>
    /// <param name="face">The font face the font was found as.</param>
    /// <param name="color">The text color.</param>
    /// <returns>The ID of the new Element.</returns>
    /// <exception cref="InvalidOperationException">The parent was removed.</exception>
    public ElementId AddText(ElementId parent, Point origin, string content, Font font, FontFace face, Color color)
    {
        var index = Append(parent, ElementKind.Text);
        Place(index, new Rect(origin.X, origin.Y, 0f, 0f));
        _fill[index] = color;
        _content[index] = content;
        _font[index] = font;
        _face[index] = face;
        _ownFont[index] = true;
        _ownColor[index] = true;
        _wrapping[index] = TextWrapping.Wrap;
        _shaped[index] ??= new ShapedText();
        MarkForShaping(index);
        SetCounts(index, 0, 1);
        TextCount++;

        return new ElementId(index, _generation[index]);
    }

    /// <summary>Removes an Element and every Element below it.</summary>
    /// <param name="id">The Element, which is not the root.</param>
    /// <exception cref="InvalidOperationException">The Element was already removed.</exception>
    public void Remove(ElementId id)
    {
        var top = Index(id);
        var above = _parent[top];
        Unlink(top);

        // Children are freed before their parents, walking the links themselves, so removal needs no stack and allocates nothing.
        var index = top;
        while (true)
        {
            while (_firstChild[index] != None)
                index = _firstChild[index];

            if (index == top)
                break;

            var parent = _parent[index];
            _firstChild[parent] = _nextSibling[index];
            Free(index);
            index = parent;
        }

        Free(top);
        InvalidateChildren(above);
    }

    /// <summary>Marks an Element whose looks changed, so the next draw list redraws it.</summary>
    /// <param name="id">The Element.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void MarkDamaged(ElementId id) => _damaged[Index(id)] = true;

    /// <summary>Gets whether an Element is still in the tree.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> until the Element is removed.</returns>
    public bool IsAlive(ElementId id) => _generation[id.Index] == id.Generation;

    /// <summary>Keeps the setup of the Component that returned an Element, after those of Components it wraps.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="setup">The setup.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void AttachSetup(ElementId id, ComponentSetup setup)
    {
        var index = Index(id);
        if (_setup[index] is not { } last)
        {
            _setup[index] = setup;
            _setupCount++;
            return;
        }

        while (last.Outer is not null)
            last = last.Outer;

        last.Outer = setup;
    }

    /// <summary>Keeps a Binding until it ends or its Element is removed.</summary>
    /// <param name="binding">The Binding.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void AttachBinding(Binding binding)
    {
        var index = Index(binding.Element);
        if (_binding[index] is { } latest)
        {
            latest.Previous = binding;
            binding.Next = latest;
        }

        _binding[index] = binding;
    }

    /// <summary>Forgets a Binding that has ended.</summary>
    /// <param name="binding">The Binding, whose Element is still in the tree.</param>
    public void DetachBinding(Binding binding)
    {
        var index = Index(binding.Element);
        if (binding.Previous is { } previous)
            previous.Next = binding.Next;
        else
            _binding[index] = binding.Next;

        if (binding.Next is { } next)
            next.Previous = binding.Previous;

        binding.Previous = null;
        binding.Next = null;
    }

    /// <summary>Detaches the setups of an Element and of every Element below it.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for every Element.</param>
    /// <returns>The setups, children before parents and earlier siblings first, or <see langword="null"/> when there are none.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public List<ComponentSetup>? TakeSetups(ElementId id)
    {
        var top = Index(id);
        if (_setupCount == 0)
            return null;

        List<ComponentSetup>? setups = null;
        var index = Deepest(top);
        while (true)
        {
            if (_setup[index] is { } first)
            {
                setups ??= [];
                for (var setup = first; setup is not null; setup = setup.Outer)
                    setups.Add(setup);

                _setup[index] = null;
                _setupCount--;
            }

            if (index == top)
                return setups;

            index = _nextSibling[index] != None ? Deepest(_nextSibling[index]) : _parent[index];
        }
    }

    /// <summary>Throws unless an Element is still in the tree.</summary>
    /// <param name="id">The Element.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void VerifyAlive(ElementId id) => Index(id);

    /// <summary>Gets where an Element is within the window now, whether or not a frame has drawn it there.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>Its top-left corner, in physical pixels from the top-left corner of the client area.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Point WindowPosition(ElementId id)
    {
        var origin = default(WindowOrigin);
        var isHeld = true;
        for (var i = Index(id); i != None; i = _parent[i])
        {
            origin = origin.Offset(_bounds[i]);

            // A fixed Element and what is above it do not move with scrolling or sticking; the sticking is that of the last frame.
            if (_positioning[i] == Positioning.Fixed)
                isHeld = false;

            if (isHeld)
                origin = new WindowOrigin(origin.X + _shiftX[_parent[i]] + _stickX[i], origin.Y + _shiftY[_parent[i]] + _stickY[i]);
        }

        return origin.ToPoint();
    }

    /// <summary>Gets a reference to the rectangle of an Element.</summary>
    /// <param name="id">The Element whose rectangle to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref Rect Bounds(ElementId id) => ref _bounds[Index(id)];

    /// <summary>Gets a reference to the fill color of an Element.</summary>
    /// <param name="id">The Element whose fill to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref Color Fill(ElementId id) => ref _fill[Index(id)];

    /// <summary>Gets a reference to the corner radius of an Element.</summary>
    /// <param name="id">The Element whose corner radius to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref float CornerRadius(ElementId id) => ref _cornerRadius[Index(id)];

    /// <summary>Gets the text of a Text.</summary>
    /// <param name="id">The Text.</param>
    /// <returns>The text.</returns>
    public string Content(ElementId id) => _content[Index(id)];

    /// <summary>Gets the font of a Text.</summary>
    /// <param name="id">The Text.</param>
    /// <returns>The font.</returns>
    public Font Font(ElementId id) => _font[Index(id)];

    /// <summary>Gets whether a Text must be shaped again before it is drawn.</summary>
    /// <param name="id">The Text.</param>
    /// <returns><see langword="true"/> when its text or font changed since it was last shaped.</returns>
    public bool NeedsShaping(ElementId id) => _needsShaping[Index(id)];

    /// <summary>Changes the text of a Text, which must then be shaped again.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="content">The new text.</param>
    public void SetContent(ElementId id, string content)
    {
        var index = Index(id);
        _content[index] = content;
        MarkForShaping(index);
    }

    /// <summary>Changes the font of a Text, which must then be shaped again.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="font">The new font.</param>
    /// <param name="face">The font face the new font was found as.</param>
    public void SetFont(ElementId id, Font font, FontFace face)
    {
        var index = Index(id);
        _font[index] = font;
        _face[index] = face;
        MarkForShaping(index);
    }

    /// <summary>Gets whether a Text wraps or stays on one line.</summary>
    /// <param name="id">The Text.</param>
    /// <returns>The wrapping.</returns>
    public TextWrapping Wrapping(ElementId id) => _wrapping[Index(id)];

    /// <summary>Changes whether a Text wraps, after which it must be shaped again.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="wrapping">The wrapping.</param>
    public void SetWrapping(ElementId id, TextWrapping wrapping)
    {
        var index = Index(id);
        _wrapping[index] = wrapping;
        MarkForShaping(index);

        // The content measures the same either way, yet breaks differently under a layout.
        InvalidateSize(index);
    }

    /// <summary>Marks every Text to be shaped again before it is drawn.</summary>
    public void MarkEveryTextForShaping()
    {
        for (var i = _firstChild[None]; i != None; i = Following(i))
        {
            if (_kind[i] != ElementKind.Text)
                continue;

            _shaped[i].Reset();
            MarkForShaping(i);
        }
    }

    /// <summary>Shapes every Text that must be shaped before it is drawn.</summary>
    /// <param name="shaper">The shaper.</param>
    /// <returns>The number of Texts shaped.</returns>
    public int ShapeChangedTexts(TextShaper shaper)
    {
        var shaped = 0;
        for (var i = 1; i < _used && ChangedTextCount > 0; i++)
        {
            if (!_needsShaping[i])
                continue;

            Shape(new ElementId(i, _generation[i]), shaper);
            shaped++;
        }

        return shaped;
    }

    /// <summary>Shapes what changed of one Text, which allocates only when the Text outgrows the arrays it is kept in.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="shaper">The shaper.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the line breaker gave an answer that makes no progress.</exception>
    public void Shape(ElementId id, TextShaper shaper)
    {
        var index = Index(id);
        var shaped = _shaped[index];
        shaped.Shape(shaper, _face[index]!, _font[index].Size, _content[index], _wrapping[index]);

        if (_needsShaping[index])
            ChangedTextCount--;
        _needsShaping[index] = false;

        // A Text that no layout places is as large as its content, whose lines only its own line breaks end.
        if (_layout[_parent[index]] is null)
            shaped.Wrap(shaper, float.PositiveInfinity);

        SetLine(index, shaped.Natural);
    }

    /// <summary>Breaks every Text into lines at the width it has, which decides <see cref="GlyphCount"/> and <see cref="GlyphRunCount"/>.</summary>
    /// <param name="shaper">The shaper.</param>
    /// <remarks>Call it after layout and before <see cref="WriteDrawList"/>.</remarks>
    public void WrapTexts(TextShaper shaper)
    {
        for (var i = _firstChild[None]; i != None; i = Following(i))
        {
            // A Text whose shaping threw has nothing whole to break.
            if (_kind[i] != ElementKind.Text || _needsShaping[i])
                continue;

            var shaped = _shaped[i];
            shaped.Wrap(shaper, _bounds[i].Width);
            SetCounts(i, shaped.GlyphCount, shaped.GlyphRunCount);
        }
    }

    /// <summary>Writes the draw list of every Element, in tree order, which is back to front: a parent before its children, and earlier siblings before later ones.</summary>
    /// <param name="quads">The quad destination, at least <see cref="BoxCount"/> long.</param>
    /// <param name="runs">The Glyph Run destination, at least <see cref="GlyphRunCount"/> long.</param>
    /// <param name="glyphs">The glyph destination, at least <see cref="GlyphCount"/> long.</param>
    /// <param name="images">The buffer that takes the Image quads and the clips, with room for <see cref="ImageCount"/> Image quads and <see cref="OverflowCount"/> clips and one more, and holding none.</param>
    /// <remarks>Every Text must be shaped and broken into lines with <see cref="WrapTexts"/>. The pixels of changed Elements are added to <see cref="Damage"/>.</remarks>
    public void WriteDrawList(Span<Quad> quads, Span<GlyphRun> runs, Span<Glyph> glyphs, DrawListBuffer images)
    {
        ResolveScrollers();
        BeginClips(images.Clips);
        BeginHitOrder();

        // A parent comes before its children in tree order, so its origin is already that of this draw list.
        for (var i = _firstChild[None]; i != None; i = Following(i))
        {
            var parent = _parent[i];
            if (_positioning[i] == Positioning.Sticky)
                ComputeSticky(i);

            // A scrolling parent moves its children, and a sticky Element moves itself; a fixed Element stays where the window holds it.
            var placed = _origin[parent].Offset(_bounds[i]);
            var origin = _positioning[i] == Positioning.Fixed ? PlainOrigin(i) : new WindowOrigin(placed.X + _shiftX[parent] + _stickX[i], placed.Y + _shiftY[parent] + _stickY[i]);
            if (!origin.Equals(_origin[i]))
            {
                _origin[i] = origin;
                _damaged[i] = true;
            }

            if (OverflowCount > 0)
                UpdateClip(i);

            // Layout may give an Element another size, and one that settles on the same size must redraw nothing.
            var drawn = new LayoutSize(_bounds[i].Width, _bounds[i].Height);
            if (!drawn.Equals(_drawnSize[i]))
            {
                _drawnSize[i] = drawn;
                _damaged[i] |= _kind[i] != ElementKind.Text;
            }
        }

        var quad = 0;
        var run = 0;
        var glyph = 0;
        if (_orderedCount == 0)
        {
            for (var i = _firstChild[None]; i != None; i = Following(i))
                WriteElement(i, quads, ref quad, runs, ref run, glyphs, ref glyph, images);

            (DrawnBoxCount, DrawnGlyphRunCount, DrawnGlyphCount) = (quad, run, glyph);
            EndHitOrder();

            return;
        }

        // Positioned Elements and those with a z-index are drawn where the stacking contexts put them.
        if (_paintDirty)
            BuildPaintOrder();

        for (var p = 0; p < _paintCount; p++)
            WriteElement(_paintOrder[p], quads, ref quad, runs, ref run, glyphs, ref glyph, images);

        (DrawnBoxCount, DrawnGlyphRunCount, DrawnGlyphCount) = (quad, run, glyph);
        EndHitOrder();
    }

    /// <summary>Writes the draw list entries of one Element, whose origin and size are those of this draw list.</summary>
    /// <param name="i">The index of the Element.</param>
    /// <param name="quads">The quad destination.</param>
    /// <param name="quad">The number of quads written, which grows by what this Element adds.</param>
    /// <param name="runs">The Glyph Run destination.</param>
    /// <param name="run">The number of Glyph Runs written, which grows by what this Element adds.</param>
    /// <param name="glyphs">The glyph destination.</param>
    /// <param name="glyph">The number of glyphs written, which grows by what this Element adds.</param>
    /// <param name="images">The buffer that takes the Image quads.</param>
    private void WriteElement(int i, Span<Quad> quads, ref int quad, Span<GlyphRun> runs, ref int run, Span<Glyph> glyphs, ref int glyph, DrawListBuffer images)
    {
        if (_kind[i] == ElementKind.Group)
        {
            _damaged[i] = false;
            return;
        }

        RecordHit(i);

        var clip = OverflowCount == 0 ? 0 : _clipIndex[i];
        if (_kind[i] == ElementKind.Text)
        {
            // A Text compares its lines, so a change to some of them redraws only those.
            var place = WindowBounds(i);
            _covered[i] = _shaped[i].Redamage(place.X, place.Y, _damaged[i], _covered[i], Damage);
            _damaged[i] = false;
            var firstRun = run;
            _shaped[i].Write(place.X, place.Y, _fill[i], quad, runs, ref run, glyphs, ref glyph);
            if (clip != 0)
            {
                for (var r = firstRun; r < run; r++)
                    runs[r] = runs[r] with { ClipIndex = clip };
            }

            return;
        }

        if (_damaged[i])
            Redamage(i);

        if (_kind[i] == ElementKind.Image)
        {
            WriteImage(i, images, quad, run, clip);
            return;
        }

        quads[quad++] = new Quad(WindowBounds(i), _fill[i], _cornerRadius[i], clip);
    }

    /// <summary>Changes how many glyphs and Glyph Runs a Text counts toward the totals.</summary>
    /// <param name="index">The index of the Text.</param>
    /// <param name="glyphs">The number of glyphs.</param>
    /// <param name="runs">The number of Glyph Runs.</param>
    private void SetCounts(int index, int glyphs, int runs)
    {
        GlyphCount += glyphs - _glyphCount[index];
        GlyphRunCount += runs - _runCount[index];
        _glyphCount[index] = glyphs;
        _runCount[index] = runs;
    }

    /// <summary>Adds to <see cref="Damage"/> the pixels a changed Element covered before and covers now.</summary>
    /// <param name="index">The index of the Element.</param>
    private void Redamage(int index)
    {
        var covered = Coverage(index);
        Damage.Add(_covered[index]);
        Damage.Add(covered);
        _covered[index] = covered;
        _damaged[index] = false;
    }

    /// <summary>Gets the pixels an Element that is no Text may paint.</summary>
    /// <param name="index">The index of an Element whose origin is up to date.</param>
    /// <returns>The pixels.</returns>
    private PixelRect Coverage(int index) =>

        // An Image covers the pixels a Box of the same rectangle would.
        new Quad(WindowBounds(index), _fill[index], _cornerRadius[index]).Coverage;

    /// <summary>Gets the rectangle of an Element where the draw list being written places it.</summary>
    /// <param name="index">The index of an Element whose origin is up to date.</param>
    /// <returns>The rectangle, in physical pixels from the top-left corner of the client area.</returns>
    private Rect WindowBounds(int index)
    {
        var position = _origin[index].ToPoint();

        return _bounds[index] with { X = position.X, Y = position.Y };
    }

    /// <summary>Marks an Element and every Element below it as changed.</summary>
    /// <param name="top">The index of the Element.</param>
    private void MarkSubtreeDamaged(int top)
    {
        var index = Deepest(top);
        while (true)
        {
            _damaged[index] = true;
            if (index == top)
                return;

            index = _nextSibling[index] != None ? Deepest(_nextSibling[index]) : _parent[index];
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

    /// <summary>Gets the index of an Element that is still in the tree.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The index.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    private int Index(ElementId id)
    {
        if (_generation[id.Index] != id.Generation)
            throw new InvalidOperationException("The Element was removed, so its handle can no longer be used.");

        return id.Index;
    }

    /// <summary>Gets the Element that follows another in tree order.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns>Its first child, or the next sibling of it or of its closest ancestor that has one, or <see cref="None"/> after the last Element.</returns>
    private int Following(int index)
    {
        var next = _firstChild[index] != None ? _firstChild[index] : AfterSubtree(index);

        // A hidden Element is never reached, so neither is anything below it.
        while (_hiddenCount > 0 && next != None && _hidden[next])
            next = AfterSubtree(next);

        return next;
    }

    /// <summary>Gets the Element that follows a subtree in tree order.</summary>
    /// <param name="index">The index of the top of the subtree.</param>
    /// <returns>The next sibling of the Element or of its closest ancestor that has one, or <see cref="None"/> after the last Element.</returns>
    private int AfterSubtree(int index)
    {
        while (index != None && _nextSibling[index] == None)
            index = _parent[index];

        return _nextSibling[index];
    }

    /// <summary>Gets the first Element in the subtree of another whose children come before their parents.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns>Its first child's first child and so on, or the Element itself when it has no children.</returns>
    private int Deepest(int index)
    {
        while (_firstChild[index] != None)
            index = _firstChild[index];

        return index;
    }

    /// <summary>Takes an Element out of its parent's list of children.</summary>
    /// <param name="index">The index of the Element.</param>
    private void Unlink(int index)
    {
        var parent = _parent[index];
        var previous = _previousSibling[index];
        var next = _nextSibling[index];

        if (previous == None)
            _firstChild[parent] = next;
        else
            _nextSibling[previous] = next;

        if (next == None)
            _lastChild[parent] = previous;
        else
            _previousSibling[next] = previous;
    }

    /// <summary>Releases the index of a removed Element, which then waits on the free list.</summary>
    /// <param name="index">The index of an Element with no children left.</param>
    private void Free(int index)
    {
        Clear(index);
        _generation[index]++;
        _environment[index] = null!;
        _lastChild[index] = None;
        _nextSibling[index] = _firstFree;
        _firstFree = index;
    }

    /// <summary>Ends the Bindings of an Element and drops what it draws.</summary>
    /// <param name="index">The index of the Element.</param>
    private void Clear(int index)
    {
        while (_binding[index] is { } binding)
            binding.Dispose();

        // A Group sets no position of its own, so what reuses this index must not find the old one.
        _bounds[index] = default;
        ClearLayout(index);
        ClearTextInheritance(index);
        ClearInput(index);
        ClearFocus(index);

        if (_kind[index] == ElementKind.Box)
        {
            BoxCount--;
        }
        else if (_kind[index] == ElementKind.Image)
        {
            ClearImage(index);
        }
        else if (_kind[index] == ElementKind.Text)
        {
            TextCount--;
            SetCounts(index, 0, 0);
            _shaped[index].Clear();
            if (_needsShaping[index])
                ChangedTextCount--;
            _needsShaping[index] = false;
            _content[index] = null!;
            _face[index] = null;
        }

        Damage.Add(_covered[index]);
        _covered[index] = default;
        _damaged[index] = false;
    }

    /// <summary>Adds an Element of a kind as the last child of a parent, reusing a free index or growing the arrays when they are full.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="kind">The kind of the Element.</param>
    /// <returns>The index of the new Element.</returns>
    /// <exception cref="InvalidOperationException">The parent was removed.</exception>
    private int Append(ElementId parent, ElementKind kind)
    {
        var parentIndex = Index(parent);
        if (HotReload.IsSupported && TryFillEmptied(parentIndex, kind, out var emptied))
            return emptied;

        var index = _firstFree;
        if (index != None)
        {
            _firstFree = _nextSibling[index];
        }
        else
        {
            if (_used == _kind.Length)
                Grow();

            index = _used++;
        }

        _kind[index] = kind;
        _parent[index] = parentIndex;
        _environment[index] = _environment[parentIndex];
        _isMirrored[index] = _isMirrored[parentIndex];
        _damaged[index] = true;
        _firstChild[index] = None;
        _lastChild[index] = None;
        Link(index, None);
        InvalidateChildren(parentIndex);

        return index;
    }

    /// <summary>Doubles the capacity of every array.</summary>
    private void Grow()
    {
        var capacity = _kind.Length * 2;
        Array.Resize(ref _setup, capacity);
        Array.Resize(ref _binding, capacity);
        Array.Resize(ref _environment, capacity);
        Array.Resize(ref _generation, capacity);
        Array.Resize(ref _parent, capacity);
        Array.Resize(ref _firstChild, capacity);
        Array.Resize(ref _lastChild, capacity);
        Array.Resize(ref _previousSibling, capacity);
        Array.Resize(ref _nextSibling, capacity);
        Array.Resize(ref _kind, capacity);
        Array.Resize(ref _bounds, capacity);
        Array.Resize(ref _origin, capacity);
        Array.Resize(ref _drawnSize, capacity);
        Array.Resize(ref _fill, capacity);
        Array.Resize(ref _cornerRadius, capacity);
        Array.Resize(ref _content, capacity);
        Array.Resize(ref _font, capacity);
        Array.Resize(ref _face, capacity);
        Array.Resize(ref _wrapping, capacity);
        Array.Resize(ref _shaped, capacity);
        Array.Resize(ref _glyphCount, capacity);
        Array.Resize(ref _runCount, capacity);
        Array.Resize(ref _needsShaping, capacity);
        Array.Resize(ref _covered, capacity);
        Array.Resize(ref _damaged, capacity);
        GrowImages(capacity);
        GrowLayout(capacity);
        GrowInput(capacity);
        GrowFocus(capacity);
    }

    /// <summary>Where an Element is within the window, added up from the positions of it and its ancestors.</summary>
    /// <param name="X">The distance from the left of the client area, in physical pixels.</param>
    /// <param name="Y">The distance from the top of the client area, in physical pixels.</param>
    private readonly record struct WindowOrigin(double X, double Y)
    {
        // Positions are added in double precision, where the order of the additions makes no difference to the result,
        // so walking down from the root and walking up from an Element place it at exactly the same point.

        /// <summary>Gets the origin of a child.</summary>
        /// <param name="bounds">The rectangle of the child, placed from this origin.</param>
        /// <returns>The origin of the child.</returns>
        public WindowOrigin Offset(Rect bounds) => new(X + bounds.X, Y + bounds.Y);

        /// <summary>Gets the origin as a point of the client area.</summary>
        /// <returns>The point.</returns>
        public Point ToPoint() => new((float)X, (float)Y);
    }

    /// <summary>The kinds of Element the store holds.</summary>
    private enum ElementKind : byte
    {
        /// <summary>A filled rectangle with rounded corners.</summary>
        Box,

        /// <summary>Lines of shaped text.</summary>
        Text,

        /// <summary>Nothing of its own; it only holds children.</summary>
        Group,

        /// <summary>A picture scaled into a rectangle with rounded corners.</summary>
        Image,
    }
}
