namespace Gooey;

/// <content>Clipping and scrolling.</content>
public readonly partial struct Element
{
    /// <summary>Gets or sets what the Element does with children that do not fit in its rectangle. The default is <see cref="Gooey.Overflow.Visible"/>.</summary>
    /// <remarks>
    /// <para>
    /// A <see cref="Gooey.Overflow.Clip"/> or <see cref="Gooey.Overflow.Scroll"/> Element draws what is below it only inside
    /// its rectangle, with the rounded corners of its own radius where it has them, on every backend. Several Elements
    /// that clip draw what is inside all of them through the overlap of their rectangles.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// var card = window.AddBox(new Rect(8f, 8f, 200f, 80f), Color.White, cornerRadius: 12f);
    /// card.Overflow = Overflow.Clip;
    /// card.AddBox(new Rect(-20f, 0f, 400f, 40f), Color.Black); // Shown only inside the rounded card.
    /// </code>
    /// </example>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a value that is not defined.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public Overflow Overflow
    {
        get => _window.Elements.GetOverflow(_id);
        set => _window.SetElementOverflow(_id, value);
    }

    /// <summary>Gets or sets how far the content of a <see cref="Gooey.Overflow.Scroll"/> Element is scrolled, in physical pixels from the start edge of its content. The default is <c>(0, 0)</c>.</summary>
    /// <remarks>
    /// <para>
    /// Setting an offset moves what the Element holds when the next frame is drawn. Nothing is measured or arranged
    /// again, so it costs no more than the draw list does. The offset is kept inside the content: from <c>0</c> to the
    /// content size minus the viewport size, on each axis, so the property returns what the Element shows. A larger
    /// offset is remembered, and shows when the content grows to reach it.
    /// </para>
    /// <para>
    /// Offsets count from where lines start, as layout does: <c>X</c> is the distance from the start edge, which is the
    /// left in a left-to-right flow and the right in a mirrored one, so the same offset scrolls both flows the same way
    /// and a mirrored Element starts at its right edge. <c>Y</c> counts from the top.
    /// </para>
    /// <para>
    /// A Signal can drive it with <see cref="Bind{TTarget, TValue}"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// var list = window.AddBox(new Rect(0f, 0f, 200f, 300f), Color.White);
    /// list.Overflow = Overflow.Scroll;
    /// var top = new Signal&lt;Point&gt;(default);
    /// Element element = list;
    /// element.Bind(top, element, static (target, offset) =&gt; target.ScrollOffset = offset);
    /// top.Value = new Point(0f, 120f); // Shows the content from 120 pixels down.
    /// </code>
    /// </example>
    /// <exception cref="ArgumentOutOfRangeException">An axis of the offset is infinite or not a number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public Point ScrollOffset
    {
        get => _window.GetScrollOffset(_id);
        set => _window.SetElementScrollOffset(_id, value);
    }

    /// <summary>Gets the size of what the Element holds, which is its own size or, where its children reach further toward the end, the size that holds them.</summary>
    /// <remarks>
    /// <para>
    /// Layout runs first if a change waits for it. Children that are <see cref="Positioning.Fixed"/> are not counted.
    /// Scrolling does not change it.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the property is read from a thread other than the UI thread.</exception>
    public LayoutSize ContentSize => _window.GetContentSize(_id);

    /// <summary>Gets the size of the part of its content the Element shows, which is the size of its rectangle.</summary>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the property is read from a thread other than the UI thread.</exception>
    public LayoutSize ViewportSize => new(LayoutBounds.Width, LayoutBounds.Height);
}
