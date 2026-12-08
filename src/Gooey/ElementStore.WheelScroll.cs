namespace Gooey;

/// <content>
/// Scrolling an Element by a distance, as the wheel and touch pans ask for it.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>Gets how far an Element can scroll to the end of its content.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The distance along the flow and down, which is <c>(0, 0)</c> for an Element that does not scroll.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Point GetScrollRange(ElementId id)
    {
        var index = Index(id);
        if (_overflow[index] != Overflow.Scroll)
            return default;

        ResolveScroll(index);

        return new Point(Math.Max(0f, _scrollContent[index].Width - _bounds[index].Width), Math.Max(0f, _scrollContent[index].Height - _bounds[index].Height));
    }

    /// <summary>Scrolls an Element by a distance, as far as its content allows.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="delta">The distance along the flow and down.</param>
    /// <returns><see langword="true"/> when the Element moved along an axis that <paramref name="delta"/> asks to move along, so it used the distance; <see langword="false"/> when it is at the end of its range that way or does not scroll.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool TryScrollBy(ElementId id, Point delta)
    {
        var range = GetScrollRange(id);
        var current = GetScrollOffset(id);
        var x = delta.X == 0f ? current.X : Math.Clamp(current.X + delta.X, 0f, range.X);
        var y = delta.Y == 0f ? current.Y : Math.Clamp(current.Y + delta.Y, 0f, range.Y);
        if (x == current.X && y == current.Y)
            return false;

        SetScrollOffset(id, new Point(x, y));

        return true;
    }
}
