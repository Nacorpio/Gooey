namespace Gooey.Rendering.D3D12;

/// <summary>Adjacent rows of an <see cref="AtlasPage"/> that an eviction strategy picked.</summary>
/// <param name="First">The index of the first row.</param>
/// <param name="Count">The number of rows.</param>
/// <param name="Age">The age of the most recently drawn of the rows.</param>
internal readonly record struct AtlasSelection(int First, int Count, long Age);
