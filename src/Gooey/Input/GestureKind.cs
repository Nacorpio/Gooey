namespace Gooey.Input;

/// <summary>The gesture a <see cref="GestureInput"/> reports.</summary>
public enum GestureKind : byte
{
    /// <summary>A press and release of the primary button, with the pointer moving less than the drag threshold.</summary>
    Click,

    /// <summary>The second click of two within the double click time and distance.</summary>
    DoubleClick,

    /// <summary>A press and release of the secondary button, or a long press of touch or pen.</summary>
    SecondaryClick,

    /// <summary>A pressed pointer moved past the drag threshold.</summary>
    DragStart,

    /// <summary>A dragged pointer moved.</summary>
    DragMove,

    /// <summary>A dragged pointer was released.</summary>
    DragEnd,

    /// <summary>A drag was taken away, by Escape or because the pointer was lost.</summary>
    DragCancel,
}
