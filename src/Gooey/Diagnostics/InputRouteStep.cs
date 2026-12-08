using Gooey.Input;

namespace Gooey.Diagnostics;

/// <summary>One Interceptor or Behavior that an Input Event reached on its route.</summary>
/// <remarks>
/// <para>
/// A step keeps a reference to the Interceptor or Behavior, not its name, so recording builds no string. The
/// <see cref="Label"/> is resolved when it is read, from the label the app set, else from the type.
/// </para>
/// </remarks>
public readonly struct InputRouteStep
{
    /// <summary>The Interceptor or the Behavior.</summary>
    private readonly object? _handler;

    /// <summary>Creates a step.</summary>
    /// <param name="element">The Element the handler is attached to.</param>
    /// <param name="phase">Where the event was on its route.</param>
    /// <param name="handler">The Interceptor or the Behavior.</param>
    /// <param name="isHandled">Whether the handler handled the event.</param>
    internal InputRouteStep(ElementId element, InputPhase phase, object handler, bool isHandled)
    {
        Element = element;
        Phase = phase;
        _handler = handler;
        IsHandled = isHandled;
    }

    /// <summary>Gets the Element the Interceptor or Behavior is attached to.</summary>
    public ElementId Element { get; }

    /// <summary>Gets where the event was on its route when the handler ran.</summary>
    public InputPhase Phase { get; }

    /// <summary>Gets whether the handler handled the event, which ended its route.</summary>
    public bool IsHandled { get; }

    /// <summary>Gets whether the handler is an Interceptor, and not a Behavior.</summary>
    public bool IsInterceptor => Phase == InputPhase.Intercept;

    /// <summary>Gets the name of the Interceptor or Behavior: the label the app set, else the type name of a Behavior, else the case of Input Event of an Interceptor, as <c>Interceptor&lt;PointerInput&gt;</c>. It is an empty string for a default step.</summary>
    public string Label => _handler switch
    {
        Behavior behavior => behavior.Label ?? behavior.GetType().Name,
        InterceptorEntry interceptor => interceptor.Label,
        _ => string.Empty,
    };

    /// <summary>Makes the step that is this one, marked as having handled the event.</summary>
    /// <returns>The new step.</returns>
    internal InputRouteStep AsHandled() => new(Element, Phase, _handler!, true);
}
