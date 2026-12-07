namespace Gooey;

/// <summary>A layout that keeps something about each item of the collection it lays out, and so must hear when the items change.</summary>
/// <remarks>
/// <para>
/// A layout over a virtualized Element, which <see cref="Element.MountVirtual"/> makes, reads
/// <see cref="LayoutChildren.Count"/> items and builds a child only when it reads that index. It may keep what it learned
/// about the items, such as their sizes, and then must be told when an item is inserted, removed or moved, so that what
/// it kept stays with the right item. The framework calls <see cref="ItemsChanged"/> before the layout runs again.
/// </para>
/// </remarks>
public interface IVirtualizingLayout : ILayout
{
    /// <summary>Tells the layout that one edit of the collection happened.</summary>
    /// <param name="kind">What the edit did.</param>
    /// <param name="index">The index the edit concerns: where an item was inserted or removed, or where it went to.</param>
    /// <param name="oldIndex">Where a moved item was; <c>-1</c> for the other edits.</param>
    public void ItemsChanged(CollectionChangeKind kind, int index, int oldIndex);
}
