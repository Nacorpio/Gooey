using Gooey.Input;

namespace Gooey;

public readonly partial struct Element
{
    /// <summary>Gets or sets the shape of the mouse cursor over the Element. The default is <see cref="CursorShape.Arrow"/>.</summary>
    /// <remarks>
    /// <para>
    /// Setting it attaches a <see cref="CursorBehavior"/>, which the window applies when the mouse enters or leaves an
    /// Element, so it costs nothing per frame. An Element that never set it shows the cursor of its nearest ancestor that did.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public CursorShape Cursor
    {
        get => _window.GetCursor(_id);
        set => _window.SetCursor(_id, value);
    }
}
