namespace Gooey.Components;

/// <summary>The states of an Element that a screen reader or an Agent hears, declared as data by the Behavior that sets them.</summary>
[Flags]
public enum AutomationStates : byte
{
    /// <summary>The Element has none of the other states.</summary>
    None = 0,

    /// <summary>The Element does not take input.</summary>
    Disabled = 1,

    /// <summary>The Element is being pressed, by the pointer or the keyboard.</summary>
    Pressed = 2,

    /// <summary>The Element has keyboard focus.</summary>
    Focused = 4,

    /// <summary>The Element is on: a Toggle Button is pressed in, a Checkbox is checked, a Switch is on.</summary>
    Checked = 8,

    /// <summary>The Element is neither checked nor unchecked, as a Checkbox is when it stands for a group of which only some are checked.</summary>
    Mixed = 16,
}
