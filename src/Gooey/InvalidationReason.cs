namespace Gooey;

/// <summary>Why an Invalidation Cause was recorded.</summary>
public enum InvalidationReason
{
    /// <summary>A write changed the value of a Signal.</summary>
    SignalWrite,

    /// <summary>An Element was added.</summary>
    ElementAdded,

    /// <summary>A property of an Element changed.</summary>
    ElementChanged,

    /// <summary>An Element, and with it every Element below it, was removed.</summary>
    ElementRemoved,

    /// <summary>An Element moved among its siblings, which changes the order they are drawn in.</summary>
    ElementMoved,

    /// <summary>The background of a window changed.</summary>
    BackgroundChanged,

    /// <summary>The size of a window changed.</summary>
    WindowResized,

    /// <summary>The app asked for a window to be redrawn, with <see cref="Window.Invalidate"/> or a new <see cref="Window.DamageStrategy"/>.</summary>
    Requested,

    /// <summary>Layout must run because the layout of an Element was set, removed or invalidated, or a layout value of an Element changed.</summary>
    LayoutChanged,

    /// <summary>Layout must run because an Element with a layout got, lost or reordered a child.</summary>
    LayoutChildrenChanged,

    /// <summary>
    /// Layout must run because an Element wants another size where a layout takes part: its given size, the content of a
    /// Text or the picture of an Image changed, or, for the window itself, the window was resized.
    /// </summary>
    LayoutSizeChanged,

    /// <summary>Layout must run because the <see cref="Gooey.FlowDirection"/> of an Element, or of the window, changed.</summary>
    FlowDirectionChanged,

    /// <summary>The positioning or the offsets of an Element changed, so layout may place it somewhere else or give its siblings its room.</summary>
    PositioningChanged,

    /// <summary>The z-index of an Element changed, so Elements may be drawn in another order.</summary>
    StackingOrderChanged,

    /// <summary>What an Element does with content outside its rectangle changed, so its subtree is clipped or not.</summary>
    OverflowChanged,

    /// <summary>The scroll offset of an Element changed, so its content moved.</summary>
    ScrollOffsetChanged,

    /// <summary>The interaction state of an Element changed, as when the pointer entered it or a press began, so its Style for the state is applied.</summary>
    InteractionStateChanged,
}
