namespace Gooey;

/// <content>Layout.</content>
public readonly partial struct Box
{
    /// <inheritdoc cref="Element.Layout"/>
    public ILayout? Layout
    {
        get => _window.Elements.Layout(_id);
        set => _window.SetLayout(_id, value);
    }

    /// <inheritdoc cref="Element.FlowDirection"/>
    public FlowDirection FlowDirection
    {
        get => _window.Elements.Flow(_id);
        set => _window.SetElementFlowDirection(_id, value);
    }

    /// <inheritdoc cref="Element.LayoutBounds"/>
    public Rect LayoutBounds => _window.GetLayoutBounds(_id);
}
