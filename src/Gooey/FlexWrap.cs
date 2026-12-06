namespace Gooey;

/// <summary>Whether a flex layout breaks its items onto new lines when they do not fit along the axis.</summary>
public enum FlexWrap
{
    /// <summary>All items stay on one line, and shrink where they do not fit.</summary>
    NoWrap,

    /// <summary>Items that do not fit start a new line after the present one.</summary>
    Wrap,

    /// <summary>Items that do not fit start a new line before the present one, so lines follow each other from the bottom, and the start across the axis is the bottom for alignment and margins.</summary>
    WrapReverse,
}
