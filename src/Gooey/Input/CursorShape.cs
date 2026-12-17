namespace Gooey.Input;

/// <summary>The shape of the mouse cursor over an Element.</summary>
public enum CursorShape : byte
{
    /// <summary>The standard arrow.</summary>
    Arrow,

    /// <summary>A hand, over something that can be clicked.</summary>
    Hand,

    /// <summary>An I-beam, over text that can be selected or edited.</summary>
    Text,

    /// <summary>A double arrow pointing left and right, to resize the width of something.</summary>
    ResizeHorizontal,

    /// <summary>A double arrow pointing up and down, to resize the height of something.</summary>
    ResizeVertical,

    /// <summary>A double arrow pointing from the top-left corner to the bottom-right corner.</summary>
    ResizeNorthWestSouthEast,

    /// <summary>A double arrow pointing from the top-right corner to the bottom-left corner.</summary>
    ResizeNorthEastSouthWest,

    /// <summary>A cross of arrows, to move something.</summary>
    Move,

    /// <summary>A crossed circle, over something that does not accept the action.</summary>
    NotAllowed,
}
