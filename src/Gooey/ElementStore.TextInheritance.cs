using Gooey.Rendering;

namespace Gooey;

/// <content>
/// Text properties that inherit. An Element can set a font and a text color for the Texts below it. Each Text keeps the
/// value it is drawn with, resolved when it is created or when a value above it changes, and whether the value is its
/// own. A change walks the Elements below the one that changed, over the links so it needs no stack, and passes over
/// subtrees that set a value of their own, so only the Texts that read the value are touched.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The font each Element sets for the Texts below it, or <see langword="null"/> for none.</summary>
    private Font?[] _textFont = new Font?[InitialCapacity];

    /// <summary>The font face the font of each Element was found as.</summary>
    private FontFace?[] _textFace = new FontFace?[InitialCapacity];

    /// <summary>The text color each Element sets for the Texts below it, or <see langword="null"/> for none.</summary>
    private Color?[] _textColor = new Color?[InitialCapacity];

    /// <summary>Whether each Text has a font of its own.</summary>
    private bool[] _ownFont = new bool[InitialCapacity];

    /// <summary>Whether each Text has a color of its own.</summary>
    private bool[] _ownColor = new bool[InitialCapacity];

    /// <summary>Gets the font an Element sets for the Texts below it.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The font, or <see langword="null"/> when it sets none.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Font? TextFont(ElementId id) => _textFont[Index(id)];

    /// <summary>Gets the text color an Element sets for the Texts below it.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The color, or <see langword="null"/> when it sets none.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Color? TextColor(ElementId id) => _textColor[Index(id)];

    /// <summary>Sets or clears the font an Element sets for the Texts below it.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="font">The font, or <see langword="null"/> to set none.</param>
    /// <param name="face">The font face of <paramref name="font"/>, or <see langword="null"/> when <paramref name="font"/> is.</param>
    /// <returns><see langword="true"/> when a Text changed.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetTextFont(ElementId id, Font? font, FontFace? face)
    {
        var top = Index(id);
        if (_textFont[top] == font)
            return false;

        _textFont[top] = font;
        _textFace[top] = face;
        if (font is not { } effective)
        {
            // Without a value of its own the Element passes on the one above it, and nothing changes where none is set.
            if (!TryFindFont(top, out effective, out face))
                return false;
        }

        return Propagate(top, true, effective, face, default);
    }

    /// <summary>Sets or clears the text color an Element sets for the Texts below it.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="color">The color, or <see langword="null"/> to set none.</param>
    /// <returns><see langword="true"/> when a Text changed.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetTextColor(ElementId id, Color? color)
    {
        var top = Index(id);
        if (_textColor[top] == color)
            return false;

        _textColor[top] = color;

        return Propagate(top, false, default, null, color ?? FindColor(top, Color.Black));
    }

    /// <summary>Finds the font an Element would pass on to the Texts below it.</summary>
    /// <param name="parent">The Element the Text is below.</param>
    /// <param name="font">The font of the nearest Element at or above <paramref name="parent"/> that sets one.</param>
    /// <param name="face">The font face of <paramref name="font"/>.</param>
    /// <returns><see langword="true"/> when an Element sets a font.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool TryFindFont(ElementId parent, out Font font, out FontFace face)
    {
        var found = TryFindFont(Index(parent), out font, out var found2);
        face = found2!;

        return found;
    }

    /// <summary>Finds the text color an Element passes on to the Texts below it.</summary>
    /// <param name="parent">The Element the Text is below.</param>
    /// <returns>The color of the nearest Element at or above <paramref name="parent"/> that sets one, or black.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Color FindColor(ElementId parent) => FindColor(Index(parent), Color.Black);

    /// <summary>Makes a Text take its font from above again, after it had one of its own.</summary>
    /// <param name="id">The Text.</param>
    /// <returns><see langword="true"/> when the font changed.</returns>
    /// <exception cref="InvalidOperationException">The Text was removed, or no Element above it sets a font.</exception>
    public bool ResetFont(ElementId id)
    {
        var index = Index(id);
        if (!TryFindFont(_parent[index], out var font, out var face))
            throw new InvalidOperationException("No Element above the Text sets TextFont, so there is no font to take again.");

        _ownFont[index] = false;

        return ApplyFont(index, font, face);
    }

    /// <summary>Makes a Text take its color from above again, after it had one of its own.</summary>
    /// <param name="id">The Text.</param>
    /// <returns><see langword="true"/> when the color changed.</returns>
    /// <exception cref="InvalidOperationException">The Text was removed.</exception>
    public bool ResetColor(ElementId id)
    {
        var index = Index(id);
        _ownColor[index] = false;

        return ApplyColor(index, FindColor(_parent[index], Color.Black));
    }

    /// <summary>Makes a Text keep its font, whatever the Elements above it set.</summary>
    /// <param name="id">The Text.</param>
    /// <exception cref="InvalidOperationException">The Text was removed.</exception>
    public void KeepFont(ElementId id) => _ownFont[Index(id)] = true;

    /// <summary>Makes a Text keep its color, whatever the Elements above it set.</summary>
    /// <param name="id">The Text.</param>
    /// <exception cref="InvalidOperationException">The Text was removed.</exception>
    public void KeepColor(ElementId id) => _ownColor[Index(id)] = true;

    /// <summary>Makes a Text take its font and color from above, after it was added with a font and a color.</summary>
    /// <param name="id">The Text.</param>
    /// <exception cref="InvalidOperationException">The Text was removed.</exception>
    public void InheritFontAndColor(ElementId id)
    {
        var index = Index(id);
        _ownFont[index] = false;
        _ownColor[index] = false;
    }

    /// <summary>Finds the nearest font at or above an Element.</summary>
    /// <param name="from">The index of the Element to start at, which is included.</param>
    /// <param name="font">The font.</param>
    /// <param name="face">The font face.</param>
    /// <returns><see langword="true"/> when an Element sets a font.</returns>
    private bool TryFindFont(int from, out Font font, out FontFace? face)
    {
        var index = from;
        while (true)
        {
            if (_textFont[index] is { } found)
            {
                font = found;
                face = _textFace[index];

                return true;
            }

            if (index == None)
                break;

            index = _parent[index];
        }

        font = default;
        face = null;

        return false;
    }

    /// <summary>Finds the nearest text color at or above an Element.</summary>
    /// <param name="from">The index of the Element to start at, which is included.</param>
    /// <param name="fallback">The color when no Element sets one.</param>
    /// <returns>The color.</returns>
    private Color FindColor(int from, Color fallback)
    {
        var index = from;
        while (true)
        {
            if (_textColor[index] is { } found)
                return found;

            if (index == None)
                return fallback;

            index = _parent[index];
        }
    }

    /// <summary>Gives a value to the Texts below an Element that read it.</summary>
    /// <param name="top">The index of the Element whose value changed.</param>
    /// <param name="isFont"><see langword="true"/> for the font, <see langword="false"/> for the color.</param>
    /// <param name="font">The font, when <paramref name="isFont"/>.</param>
    /// <param name="face">The font face of <paramref name="font"/>.</param>
    /// <param name="color">The color, when not <paramref name="isFont"/>.</param>
    /// <returns><see langword="true"/> when a Text changed.</returns>
    private bool Propagate(int top, bool isFont, Font font, FontFace? face, Color color)
    {
        var changed = false;
        var index = top;
        while (true)
        {
            if (index != top && _kind[index] == ElementKind.Text)
                changed |= isFont ? ApplyFont(index, font, face) : ApplyColor(index, color);

            // The walk follows the links, so it needs no stack, and passes over subtrees that set a value of their own.
            var next = FirstReading(_firstChild[index], isFont);
            while (next == None)
            {
                if (index == top)
                    return changed;

                next = FirstReading(_nextSibling[index], isFont);
                if (next == None)
                    index = _parent[index];
            }

            index = next;
        }
    }

    /// <summary>Gets the first Element from a sibling on that does not set the value that changed.</summary>
    /// <param name="index">The index of an Element, or <see cref="None"/>.</param>
    /// <param name="isFont"><see langword="true"/> for the font, <see langword="false"/> for the color.</param>
    /// <returns>The index, or <see cref="None"/>.</returns>
    private int FirstReading(int index, bool isFont)
    {
        while (index != None && (isFont ? _textFont[index] is not null : _textColor[index] is not null))
            index = _nextSibling[index];

        return index;
    }

    /// <summary>Gives a font to a Text that has none of its own.</summary>
    /// <param name="index">The index of the Text.</param>
    /// <param name="font">The font.</param>
    /// <param name="face">The font face.</param>
    /// <returns><see langword="true"/> when the Text changed.</returns>
    private bool ApplyFont(int index, Font font, FontFace? face)
    {
        if (_ownFont[index] || _font[index] == font)
            return false;

        _font[index] = font;
        _face[index] = face;
        MarkForShaping(index);
        Record(index, InvalidationReason.ElementChanged);

        return true;
    }

    /// <summary>Gives a color to a Text that has none of its own.</summary>
    /// <param name="index">The index of the Text.</param>
    /// <param name="color">The color.</param>
    /// <returns><see langword="true"/> when the Text changed.</returns>
    private bool ApplyColor(int index, Color color)
    {
        if (_ownColor[index] || _fill[index] == color)
            return false;

        _fill[index] = color;
        _damaged[index] = true;
        Record(index, InvalidationReason.ElementChanged);

        return true;
    }

    /// <summary>Forgets what an emptied or removed Element set, and whether a Text had values of its own.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearTextInheritance(int index)
    {
        _textFont[index] = null;
        _textFace[index] = null;
        _textColor[index] = null;
        _ownFont[index] = false;
        _ownColor[index] = false;
    }

    /// <summary>Grows the columns of inherited text properties.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowTextInheritance(int capacity)
    {
        Array.Resize(ref _textFont, capacity);
        Array.Resize(ref _textFace, capacity);
        Array.Resize(ref _textColor, capacity);
        Array.Resize(ref _ownFont, capacity);
        Array.Resize(ref _ownColor, capacity);
    }
}
