namespace Gooey;

/// <summary>The ID of an Element within its window, by which Invalidation Causes name Elements (ADR-0003, ADR-0011).</summary>
/// <remarks>
/// <para>
/// IDs are unique among the Elements of one window: a removed Element's index is used again with the next generation.
/// Pair an ID with <see cref="Window.Id"/> to tell the Elements of several windows apart.
/// </para>
/// </remarks>
/// <param name="Index">The index of the Element in every column of the window's Element store.</param>
/// <param name="Generation">The number of Elements that used the index before, which tells a removed Element from the one that reuses its index.</param>
public readonly record struct ElementId(int Index, int Generation)
{
    /// <summary>Gets the ID of the root of the Element tree, which stands for the window itself and is never removed.</summary>
    public static ElementId Root => default;
}
