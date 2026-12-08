using Gooey.Input;

namespace Gooey;

public sealed partial class Window
{
    /// <summary>The Element the pointer is over, or <see langword="null"/>.</summary>
    private ElementId? _pointerTarget;

    /// <summary>Gets the Element the last pointer Input Event was over, or <see langword="null"/> when the pointer is over no Element or has left the window.</summary>
    /// <remarks>It is the Element of the last frame that was drawn, so it can differ from the Elements as they are now until the next frame.</remarks>
    public Element? PointerTarget => _pointerTarget is { } id && Elements.IsAlive(id) ? new Element(this, id) : null;

    /// <summary>Finds the topmost Element that takes input at a point.</summary>
    /// <param name="position">The point, in physical pixels from the top-left corner of the client area.</param>
    /// <returns>The Element, or <see langword="null"/> over empty window area.</returns>
    /// <remarks>
    /// <para>
    /// The answer is what the last frame drew: the Element drawn last at the point wins, so stacking order and z-index
    /// decide, and the rounded corner of a Box is not part of it. An Element with <see cref="Element.IsHitTestable"/>
    /// set to <see langword="false"/> is passed over. Hit testing walks the Elements drawn, allocates nothing and runs
    /// no code of an Element.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public Element? HitTest(Point position)
    {
        VerifyUiThread();

        return Elements.TryHitTest(position, out var id) ? new Element(this, id) : null;
    }

    /// <summary>Sets whether an Element takes input.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="false"/> to let input through.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetHitTestable(ElementId id, bool value)
    {
        VerifyUiThread();

        Elements.SetHitTestable(id, value);
    }

    /// <summary>Handles an Input Event from the platform.</summary>
    /// <param name="input">The Input Event.</param>
    private void OnInput(in InputEvent input)
    {
        if (IsClosed || !input.TryGetValue(out PointerInput pointer))
            return;

        _pointerTarget = pointer.Kind is PointerEventKind.Leave or PointerEventKind.Cancel || !Elements.TryHitTest(pointer.Position, out var id)
            ? null
            : id;
    }
}
