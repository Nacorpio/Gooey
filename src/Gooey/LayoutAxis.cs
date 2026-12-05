namespace Gooey;

/// <summary>The axis a layout places children along.</summary>
public enum LayoutAxis
{
    /// <summary>From the top of the Element downwards.</summary>
    Vertical,

    /// <summary>From the start of the Element toward its end, on whichever sides of the screen its <see cref="FlowDirection"/> puts them (ADR-0019).</summary>
    Horizontal,
}
