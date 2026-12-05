namespace Gooey;

/// <summary>The axis a layout places children along.</summary>
public enum LayoutAxis
{
    /// <summary>From the top of the Element downwards.</summary>
    Vertical,

    /// <summary>From the start of the Element toward its end, which is from left to right today (ADR-0019).</summary>
    Horizontal,
}
