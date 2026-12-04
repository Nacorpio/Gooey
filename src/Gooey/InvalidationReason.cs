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
}
