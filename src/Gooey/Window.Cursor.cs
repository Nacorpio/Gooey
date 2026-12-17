using Gooey.Input;

namespace Gooey;

/// <content>The cursor shape of Elements.</content>
public sealed partial class Window
{
    /// <summary>Gets the cursor shape that an Element sets with its <see cref="CursorBehavior"/>.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The shape, or <see cref="CursorShape.Arrow"/> when the Element sets none.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    internal CursorShape GetCursor(ElementId id) => FindBehavior<CursorBehavior>(id)?.Shape ?? CursorShape.Arrow;

    /// <summary>Sets the cursor shape of an Element, by attaching a <see cref="CursorBehavior"/> or changing the one it has.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="shape">The shape.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetCursor(ElementId id, CursorShape shape)
    {
        if (FindBehavior<CursorBehavior>(id) is { } existing)
            existing.Shape = shape;
        else
            AddBehavior(id, new CursorBehavior(shape));
    }
}
