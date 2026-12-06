namespace Gooey;

/// <content>Clipping and scrolling.</content>
public readonly partial struct Box
{
    /// <inheritdoc cref="Element.Overflow"/>
    public Overflow Overflow
    {
        get => _window.Elements.GetOverflow(_id);
        set => _window.SetElementOverflow(_id, value);
    }

    /// <inheritdoc cref="Element.ScrollOffset"/>
    [SignalBindable]
    public Point ScrollOffset
    {
        get => _window.GetScrollOffset(_id);
        set => _window.SetElementScrollOffset(_id, value);
    }

    /// <inheritdoc cref="Element.ContentSize"/>
    public LayoutSize ContentSize => _window.GetContentSize(_id);

    /// <inheritdoc cref="Element.ViewportSize"/>
    public LayoutSize ViewportSize => new(LayoutBounds.Width, LayoutBounds.Height);
}
