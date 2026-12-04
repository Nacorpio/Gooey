namespace Gooey;

/// <content>Images, and the changes of the pictures they show.</content>
public sealed partial class Window
{
    /// <summary>Whether a picture the window shows got new pixels since the last frame, as <c>1</c> or <c>0</c>. Any thread may set it.</summary>
    private int _picturesChanged;

    /// <summary>Adds an Image to the window, drawn over the background and over the Elements added to the window before it and their children.</summary>
    /// <inheritdoc cref="Element.AddImage"/>
    public Image AddImage(Rect bounds, Picture picture, float cornerRadius = 0f) => AddImageTo(ElementId.Root, bounds, picture, cornerRadius);

    /// <summary>Adds an Image as the last child of an Element.</summary>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="bounds">The rectangle, in physical pixels.</param>
    /// <param name="picture">The picture.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels.</param>
    /// <returns>A handle to the new Image.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="picture"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cornerRadius"/> is negative or not a number.</exception>
    /// <exception cref="InvalidOperationException">The parent was removed, or the method is called from a thread other than the UI thread.</exception>
    internal Image AddImageTo(ElementId parent, Rect bounds, Picture picture, float cornerRadius)
    {
        ArgumentNullException.ThrowIfNull(picture);

        VerifyCornerRadius(cornerRadius, nameof(cornerRadius));
        VerifyUiThread();

        var id = Elements.AddImage(parent, bounds, picture, cornerRadius);
        ReserveDrawLists();
        Changed(id, InvalidationReason.ElementAdded);

        return new Image(this, id);
    }

    /// <summary>Changes the picture of an Image, and presents a frame if it is another picture.</summary>
    /// <param name="id">The Image.</param>
    /// <param name="picture">The new picture.</param>
    /// <exception cref="ArgumentNullException"><paramref name="picture"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Image was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetImagePicture(ElementId id, Picture picture)
    {
        ArgumentNullException.ThrowIfNull(picture);

        VerifyUiThread();
        if (ReferenceEquals(picture, Elements.Picture(id)))
            return;

        Elements.SetPicture(id, picture);
        Changed(id, InvalidationReason.ElementChanged);
    }

    /// <summary>Asks for a frame because a picture the window shows got new pixels. It may be called from any thread.</summary>
    private void OnPictureChanged()
    {
        Volatile.Write(ref _picturesChanged, 1);
        _platformWindow.RequestFrame();
    }

    /// <summary>Damages the Images whose pictures got new pixels since the last frame, so the frame that is starting redraws them.</summary>
    private void TakePictureChanges()
    {
        if (Interlocked.Exchange(ref _picturesChanged, 0) == 1 && Elements.DamageChangedPictures(Id))
            _invalid = true;
    }

    /// <summary>Stops watching every picture and lets go of the pixels the draw lists read, once the render thread has ended.</summary>
    private void ReleasePictures()
    {
        Elements.UnwatchPictures();
        foreach (var drawList in _drawLists)
            drawList.ReleasePictures();
    }
}
