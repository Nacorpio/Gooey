namespace Gooey.Input;

/// <summary>The interaction logic of an Element: it owns the Element's interaction state and responds to Input Events, and never draws (ADR-0004).</summary>
/// <remarks>
/// <para>
/// A Behavior is attached to one Element with <see cref="Element.AddBehavior{T}(T)"/>. For each Input Event, the
/// Behaviors of the target Element run first, in the order they were added, then those of its parent and each
/// ancestor up to the root, until one calls <see cref="InputContext.Handle"/>. A Behavior runs only when an event
/// arrives, so an Element that nothing is attached to costs nothing.
/// </para>
/// <para>
/// A Behavior gets the Element's <see cref="ElementId"/> and the <see cref="InputContext"/>, which offer no way to draw
/// or add Elements. A Visual styles the Element for the state a Behavior sets.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// public sealed class Counts : PointerBehavior
/// {
///     /// &lt;summary&gt;Gets the number of presses.&lt;/summary&gt;
///     public int Presses { get; private set; }
///
///     /// &lt;inheritdoc/&gt;
///     protected override void OnPointer(in PointerInput pointer, ref InputContext context)
///     {
///         if (pointer.Kind == PointerEventKind.Press)
///             Presses++;
///     }
/// }
///
/// var counts = button.AddBehavior(new Counts());
/// </code>
/// </example>
public abstract class Behavior
{
    /// <summary>Gets the Element the Behavior is attached to, or <see langword="default"/> when it is attached to none.</summary>
    public ElementId Owner { get; private set; }

    /// <summary>Gets or sets the name that Input Event route records give the Behavior. The default is <see langword="null"/>, which names it by its type.</summary>
    public string? Label { get; set; }

    /// <summary>Gets whether the Behavior is attached to an Element.</summary>
    public bool IsAttached { get; private set; }

    /// <summary>Handles an Input Event that is on its way to the Element, or that bubbled up to it.</summary>
    /// <param name="input">The Input Event.</param>
    /// <param name="context">Where the event is on its route, and the way to stop it.</param>
    public abstract void Handle(in InputEvent input, ref InputContext context);

    /// <summary>Called when the mouse pointer comes over the Element or one of its descendants.</summary>
    /// <param name="pointer">The report that moved the pointer in, with <see cref="PointerInput.Kind"/> of the report as it came.</param>
    /// <remarks>
    /// <para>
    /// The window calls it for each Element from the outermost in, only for the mouse, and not for Interceptors or
    /// ancestors of the target that were already entered. It does nothing by default. A Behavior that follows hover
    /// overrides it and <see cref="OnPointerExit"/>.
    /// </para>
    /// </remarks>
    public virtual void OnPointerEnter(in PointerInput pointer)
    {
    }

    /// <summary>Called when the mouse pointer leaves the Element and all its descendants, or leaves the window.</summary>
    /// <param name="pointer">The report that moved the pointer out.</param>
    /// <remarks>The window calls it for each Element from the innermost out, so a Behavior always gets a matching call for each <see cref="OnPointerEnter"/>, unless it is detached first.</remarks>
    public virtual void OnPointerExit(in PointerInput pointer)
    {
    }

    /// <summary>Called after the Behavior was attached to an Element.</summary>
    protected virtual void OnAttached()
    {
    }

    /// <summary>Called after the Behavior was detached, or its Element removed.</summary>
    protected virtual void OnDetached()
    {
    }

    /// <summary>Attaches the Behavior to an Element.</summary>
    /// <param name="owner">The Element.</param>
    internal void Attach(ElementId owner)
    {
        Owner = owner;
        IsAttached = true;
        OnAttached();
    }

    /// <summary>Detaches the Behavior.</summary>
    internal void Detach()
    {
        IsAttached = false;
        OnDetached();
        Owner = default;
    }
}
