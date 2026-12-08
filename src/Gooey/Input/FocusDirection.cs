namespace Gooey.Input;

/// <summary>Where <see cref="Window.MoveFocus(FocusDirection)"/> and <see cref="Window.MoveFocusInGroup(FocusDirection)"/> move focus to.</summary>
public enum FocusDirection : byte
{
    /// <summary>The stop after the focused Element.</summary>
    Next = 0,

    /// <summary>The stop before the focused Element.</summary>
    Previous = 1,

    /// <summary>The first stop.</summary>
    First = 2,

    /// <summary>The last stop.</summary>
    Last = 3,
}
