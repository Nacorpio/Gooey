namespace Gooey;

/// <summary>The ID of an Element within its window's Element store (ADR-0003).</summary>
/// <param name="Value">The index of the Element in every column of the store.</param>
internal readonly record struct ElementId(int Value);
