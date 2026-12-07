namespace Gooey;

/// <summary>Where the children of a virtualized Element come from: the items of a collection, each shown by a child built when a layout first reads it.</summary>
internal interface IItemSource
{
    /// <summary>Gets the number of items.</summary>
    public int Count { get; }

    /// <summary>Gets the child of an item, building it or reusing one if the item has none.</summary>
    /// <param name="item">The index of the item.</param>
    /// <returns>The child, which a layout places like any other.</returns>
    public ElementId Realize(int item);

    /// <summary>Lets go of the children that no layout read since the last call, so that other items can reuse them.</summary>
    public void EndPass();
}
