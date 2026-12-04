namespace Gooey;

/// <content>Images.</content>
public sealed partial class ComponentSetup
{
    /// <inheritdoc cref="Element.AddImage"/>
    /// <summary>Adds an Image where the Component is mounted.</summary>
    public Image AddImage(Rect bounds, Picture picture, float cornerRadius = 0f)
    {
        VerifyRunning();

        using var claim = HotReload.IsSupported ? OfferEmptied() : default;
        var image = _window.AddImageTo(_parent, bounds, picture, cornerRadius);
        Adopt(image);

        return image;
    }
}
