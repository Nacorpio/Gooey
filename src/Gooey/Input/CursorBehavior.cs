namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that sets the mouse cursor shown over its Element.</summary>
/// <remarks>
/// <para>
/// The window applies the cursor when the mouse enters or leaves an Element, so the Behavior costs nothing per frame and
/// never runs while the mouse stays inside. The innermost Element with a <see cref="CursorBehavior"/> wins, and an Element
/// with none shows the cursor of its nearest ancestor that has one, or the arrow.
/// </para>
/// <para>
/// A new <see cref="Shape"/> is shown from the next time the mouse enters or leaves an Element, not at once.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// button.AddBehavior(new CursorBehavior(CursorShape.Hand));
///
/// // The same, as a property of the Element.
/// splitter.Cursor = CursorShape.ResizeHorizontal;
/// </code>
/// </example>
public sealed class CursorBehavior : Behavior, ICursorSource
{
    /// <summary>Creates a Behavior that shows a cursor.</summary>
    /// <param name="shape">The shape of the cursor.</param>
    public CursorBehavior(CursorShape shape) => Shape = shape;

    /// <summary>Gets or sets the shape of the cursor while the mouse is over the Element.</summary>
    public CursorShape Shape { get; set; }

    /// <inheritdoc/>
    CursorShape ICursorSource.Cursor => Shape;

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
    }
}
