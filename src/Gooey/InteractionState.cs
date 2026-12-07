namespace Gooey;

/// <summary>The states of an Element that a Part can be styled for. They combine: a Part can be hovered and focused at once.</summary>
/// <remarks>
/// <para>
/// When several states are set, each property of a Style takes its value from the state with the highest priority that
/// sets that property, and else from the idle Style. From the highest priority down, the order is
/// <see cref="Disabled"/>, <see cref="Pressed"/>, <see cref="Hover"/>, <see cref="Focused"/> and
/// <see cref="InactiveWindow"/>. A disabled Part therefore looks disabled whatever else is set, and a pressed one looks
/// pressed under the pointer.
/// </para>
/// </remarks>
[Flags]
public enum InteractionState : byte
{
    /// <summary>No other state is set: the Part is at rest. Its Style is the base of all others.</summary>
    Idle = 0,

    /// <summary>The pointer is over the Part.</summary>
    Hover = 1,

    /// <summary>The Part is being pressed, by the pointer or the keyboard.</summary>
    Pressed = 2,

    /// <summary>The Part has keyboard focus.</summary>
    Focused = 4,

    /// <summary>The Part does not react to input.</summary>
    Disabled = 8,

    /// <summary>The window the Part is in is not the active window.</summary>
    InactiveWindow = 16,
}
