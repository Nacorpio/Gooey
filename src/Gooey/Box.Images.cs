namespace Gooey;

/// <content>Images.</content>
public readonly partial struct Box
{
    /// <summary>Adds an Image as the last child of the Box.</summary>
    /// <inheritdoc cref="Element.AddImage"/>
    public Image AddImage(Rect bounds, Picture picture, float cornerRadius = 0f) => _window.AddImageTo(_id, bounds, picture, cornerRadius);
}
