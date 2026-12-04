namespace Gooey;

/// <content>Images.</content>
public readonly partial struct Element
{
    /// <summary>Adds an Image as the last child of the Element.</summary>
    /// <param name="bounds">The rectangle the picture is scaled into, in physical pixels from the top-left corner of the client area.</param>
    /// <param name="picture">The picture.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels, where <c>0</c> draws square corners.</param>
    /// <returns>A handle that reads and changes the new Image.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="picture"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cornerRadius"/> is negative or not a number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public Image AddImage(Rect bounds, Picture picture, float cornerRadius = 0f) => _window.AddImageTo(_id, bounds, picture, cornerRadius);
}
