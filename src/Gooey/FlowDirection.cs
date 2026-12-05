namespace Gooey;

/// <summary>Which side of the screen the start of a line is on in a subtree, so the same layout serves every script.</summary>
/// <remarks>
/// <para>
/// A layout speaks of start and end only (ADR-0019). The flow direction of the Element it is on decides where those are:
/// in the <see cref="Standard"/> flow the start is the left edge, and in a <see cref="Mirrored"/> flow it is the right
/// edge, as languages such as Arabic and Hebrew read. Only what a layout places is mirrored. A position an app gives an
/// Element whose parent has no layout stays as it was given, and so does what each Element draws within its rectangle.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// window.FlowDirection = FlowDirection.Mirrored; // The whole app reads from the other side.
/// Element code = window.AddGroup();
/// code.FlowDirection = FlowDirection.Standard;   // Except this subtree.
/// </code>
/// </example>
public enum FlowDirection
{
    /// <summary>That of the parent. The window itself is then <see cref="Standard"/>.</summary>
    Inherited,

    /// <summary>A line starts where it does in scripts such as Latin and Cyrillic.</summary>
    Standard,

    /// <summary>A line starts on the other side, as in scripts such as Arabic and Hebrew.</summary>
    Mirrored,
}
