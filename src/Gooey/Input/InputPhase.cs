namespace Gooey.Input;

/// <summary>Where an Input Event is on its route when a handler runs.</summary>
public enum InputPhase : byte
{
    /// <summary>An Interceptor is running, on the way from the root down to the target.</summary>
    Intercept,

    /// <summary>A Behavior of the target Element is running.</summary>
    Target,

    /// <summary>A Behavior of an ancestor of the target is running, as the event bubbles up to the root.</summary>
    Bubble,
}
