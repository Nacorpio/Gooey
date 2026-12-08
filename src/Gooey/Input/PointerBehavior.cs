namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that responds to pointer reports only.</summary>
/// <example>
/// <code language="csharp">
/// public sealed class Hover : PointerBehavior
/// {
///     /// &lt;inheritdoc/&gt;
///     protected override void OnPointer(in PointerInput pointer, ref InputContext context) => IsOver = pointer.Kind != PointerEventKind.Leave;
///
///     /// &lt;summary&gt;Gets whether the pointer is over the Element.&lt;/summary&gt;
///     public bool IsOver { get; private set; }
/// }
/// </code>
/// </example>
public abstract class PointerBehavior : Behavior
{
    /// <inheritdoc/>
    public sealed override void Handle(in InputEvent input, ref InputContext context)
    {
        if (input.TryGetValue(out PointerInput pointer))
            OnPointer(pointer, ref context);
    }

    /// <summary>Handles a pointer report.</summary>
    /// <param name="pointer">The report.</param>
    /// <param name="context">Where the event is on its route, and the way to stop it.</param>
    protected abstract void OnPointer(in PointerInput pointer, ref InputContext context);
}
