namespace Gooey;

/// <summary>The direction the lines of an Element flow in, which decides where layouts put the start.</summary>
/// <remarks>
/// <para>
/// A subtree with <see cref="Rtl"/> is mirrored: a layout that places a child at its start puts it at the right edge of
/// the parent, so the same code serves Arabic and Hebrew. Only where layouts place children changes; sizes do not.
/// </para>
/// </remarks>
public enum FlowDirection
{
    /// <summary>The Element flows as its parent does. The window flows from left to right.</summary>
    Inherit,

    /// <summary>Lines start at the left edge and end at the right edge.</summary>
    Ltr,

    /// <summary>Lines start at the right edge and end at the left edge.</summary>
    Rtl,
}
