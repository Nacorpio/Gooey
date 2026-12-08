namespace Gooey.Input;

/// <summary>What an Interceptor or a Behavior knows about the Input Event it is handling, and the way to stop the event.</summary>
/// <remarks>
/// <para>
/// A context is a <see langword="ref"/> struct that lives for one dispatch, so handlers cannot keep it. It names Elements
/// by <see cref="ElementId"/> and offers no way to add or draw an Element: a Behavior changes interaction state and a
/// Visual draws (ADR-0004).
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// composer.Intercept&lt;PointerInput&gt;(static (in PointerInput pointer, ref InputContext context) =&gt;
/// {
///     if (pointer.Kind == PointerEventKind.Press &amp;&amp; pointer.Button == PointerButtons.Secondary)
///         context.Handle();   // No Behavior sees the right button.
/// });
/// </code>
/// </example>
public ref struct InputContext
{
    /// <summary>The window.</summary>
    private readonly Window _window;

    /// <summary>Creates a context for one dispatch.</summary>
    /// <param name="window">The window.</param>
    /// <param name="target">The Element the event is for.</param>
    internal InputContext(Window window, ElementId target)
    {
        _window = window;
        Target = target;
    }

    /// <summary>Gets the Element the Input Event is for: the topmost Element under a pointer, or the root where there is none.</summary>
    public ElementId Target { get; }

    /// <summary>Gets the Element whose Interceptor or Behavior is running.</summary>
    public ElementId Current { get; internal set; }

    /// <summary>Gets where the event is on its route.</summary>
    public InputPhase Phase { get; internal set; }

    /// <summary>Gets whether a handler stopped the event.</summary>
    public bool IsHandled { get; private set; }

    /// <summary>Gets the values the app provided to the Element whose handler is running.</summary>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public readonly EnvironmentValues Environment => _window.Elements.Environment(Current);

    /// <summary>Gives the pointer of the event to the Element whose Behavior is running, until its buttons are released.</summary>
    /// <returns><see langword="true"/> when the Element holds the pointer now. <see langword="false"/> when another Element holds it already, which keeps it until the press ends.</returns>
    /// <remarks>
    /// <para>
    /// While an Element holds the pointer, every report of that pointer goes to it, wherever the pointer is, so a press
    /// ends on the Element it began on. The hold ends after the report that releases the last button. When the system or
    /// the app takes the pointer away, the Element gets a <see cref="PointerEventKind.Cancel"/> report.
    /// </para>
    /// </remarks>
    public readonly bool CapturePointer() => _window.CapturePointer(Current);

    /// <summary>Scrolls an Element by a distance, as far as its content allows. It is how <see cref="WheelScrollBehavior"/> moves its Element.</summary>
    /// <param name="element">The Element, which scrolls when its <see cref="Element.Overflow"/> is <see cref="Overflow.Scroll"/>.</param>
    /// <param name="delta">The distance along the flow and down, in physical pixels.</param>
    /// <returns><see langword="true"/> when the Element scrolled, and <see langword="false"/> when it is at the end of its range that way or does not scroll.</returns>
    internal readonly bool ScrollBy(ElementId element, Point delta) => _window.ScrollElementBy(element, delta);

    /// <summary>Stops the event: no handler after this one sees it. An Interceptor that handles it keeps every Behavior from seeing it, and a Behavior that handles it stops bubbling.</summary>
    public void Handle() => IsHandled = true;
}
