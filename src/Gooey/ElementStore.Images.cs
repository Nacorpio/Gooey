namespace Gooey;

/// <content>Images, and the pictures the window watches for new pixels.</content>
internal sealed partial class ElementStore
{
    /// <summary>The number of Images that show each picture, which is watched while it is more than zero.</summary>
    private readonly Dictionary<Picture, int> _pictureUses = [];

    /// <summary>Whether the window has closed, so pictures are watched no more.</summary>
    private bool _isUnwatched;

    /// <summary>The picture of each Image.</summary>
    private Picture?[] _picture = new Picture?[InitialCapacity];

    /// <summary>The version of the pixels each Image showed in the last draw list, or <c>0</c> for one never written into one.</summary>
    private long[] _drawnVersion = new long[InitialCapacity];

    /// <summary>Gets or sets what runs, on any thread, when a picture that an Image shows gets new pixels.</summary>
    public Action PictureChanged { get; set; } = static () => { };

    /// <summary>Gets the number of Images, which is the number of Image quads a frame draws.</summary>
    public int ImageCount { get; private set; }

    /// <summary>Adds an Image as the last child of a parent.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="bounds">The rectangle, in physical pixels.</param>
    /// <param name="picture">The picture.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels.</param>
    /// <returns>The ID of the new Element.</returns>
    /// <exception cref="InvalidOperationException">The parent was removed.</exception>
    public ElementId AddImage(ElementId parent, Rect bounds, Picture picture, float cornerRadius)
    {
        var index = Append(parent, ElementKind.Image);
        Place(index, bounds);
        _cornerRadius[index] = cornerRadius;
        _picture[index] = picture;
        _drawnVersion[index] = 0;
        ImageCount++;
        Use(picture);

        return new ElementId(index, _generation[index]);
    }

    /// <summary>Gets the picture of an Image.</summary>
    /// <param name="id">The Image.</param>
    /// <returns>The picture.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Picture Picture(ElementId id) => _picture[Index(id)]!;

    /// <summary>Changes the picture of an Image.</summary>
    /// <param name="id">The Image.</param>
    /// <param name="picture">The new picture.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void SetPicture(ElementId id, Picture picture)
    {
        var index = Index(id);
        var resized = picture.Size != _picture[index]!.Size;
        Use(picture);
        Unuse(_picture[index]!);
        _picture[index] = picture;
        _damaged[index] = true;
        if (resized)
            InvalidateSize(index);
    }

    /// <summary>Gets the size an Image takes where it has none of its own.</summary>
    /// <param name="index">The index of the Image.</param>
    /// <returns>The size of its picture.</returns>
    private LayoutSize PictureSize(int index)
    {
        var size = _picture[index]!.Size;

        return new LayoutSize(size.Width, size.Height);
    }

    /// <summary>Marks each Image whose picture got new pixels since the last draw list, and records why.</summary>
    /// <param name="windowId">The ID of the window, for the Invalidation Causes.</param>
    /// <returns><see langword="true"/> when an Image must be redrawn.</returns>
    public bool DamageChangedPictures(long windowId)
    {
        var changed = false;
        for (var i = _firstChild[None]; i != None; i = Following(i))
        {
            if (_kind[i] != ElementKind.Image || _picture[i]!.Version == _drawnVersion[i])
                continue;

            _damaged[i] = true;
            changed = true;
            InvalidationCauseLog.RecordElement(windowId, new ElementId(i, _generation[i]), InvalidationReason.ElementChanged);
        }

        return changed;
    }

    /// <summary>Stops watching every picture, for good, for a window that has closed.</summary>
    public void UnwatchPictures()
    {
        _isUnwatched = true;
        foreach (var picture in _pictureUses.Keys)
            picture.Unwatch(PictureChanged);
    }

    /// <summary>Writes the Image quad of one Image into a draw list.</summary>
    /// <param name="index">The index of an Image whose origin is up to date.</param>
    /// <param name="drawList">The buffer that takes the quad.</param>
    /// <param name="quadIndex">The number of quads drawn before it.</param>
    /// <param name="glyphRunIndex">The number of Glyph Runs drawn before it.</param>
    /// <param name="clipIndex">The index of the clip it is drawn within.</param>
    private void WriteImage(int index, DrawListBuffer drawList, int quadIndex, int glyphRunIndex, int clipIndex)
    {
        var version = drawList.AddImage(_picture[index]!, WindowBounds(index), _cornerRadius[index], quadIndex, glyphRunIndex, clipIndex);

        // Pixels replaced since the changes of this frame were taken are drawn by it, so it must redraw them too.
        if (version != _drawnVersion[index])
            Damage.Add(_covered[index]);

        _drawnVersion[index] = version;
    }

    /// <summary>Drops what an Image draws.</summary>
    /// <param name="index">The index of the Image.</param>
    private void ClearImage(int index)
    {
        ImageCount--;
        Unuse(_picture[index]!);
        _picture[index] = null;
    }

    /// <summary>Counts one more Image of a picture, and watches the picture from the first.</summary>
    /// <param name="picture">The picture.</param>
    private void Use(Picture picture)
    {
        ref var uses = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_pictureUses, picture, out var watched);
        if (!watched && !_isUnwatched)
            picture.Watch(PictureChanged);

        uses++;
    }

    /// <summary>Counts one Image of a picture less, and stops watching the picture with the last.</summary>
    /// <param name="picture">The picture.</param>
    private void Unuse(Picture picture)
    {
        var uses = _pictureUses[picture] - 1;
        if (uses > 0)
        {
            _pictureUses[picture] = uses;
            return;
        }

        _pictureUses.Remove(picture);
        picture.Unwatch(PictureChanged);
    }

    /// <summary>Grows the columns of Images.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowImages(int capacity)
    {
        Array.Resize(ref _picture, capacity);
        Array.Resize(ref _drawnVersion, capacity);
    }
}
