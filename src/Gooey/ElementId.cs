namespace Gooey;

/// <summary>The ID of an Element within its window's Element store (ADR-0003).</summary>
/// <param name="Index">The index of the Element in every column of the store.</param>
/// <param name="Generation">The number of Elements that used the index before, which tells a removed Element from the one that reuses its index.</param>
internal readonly record struct ElementId(int Index, int Generation)
{
    /// <summary>Gets the ID of the root of the Element tree, which stands for the window itself and is never removed.</summary>
    public static ElementId Root => default;
}
