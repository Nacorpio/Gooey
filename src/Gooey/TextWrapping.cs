namespace Gooey;

/// <summary>Whether a Text breaks into lines, set with <see cref="Text.Wrapping"/>.</summary>
public enum TextWrapping
{
    /// <summary>The Text breaks into lines where it does not fit its width, and at every line break in its content.</summary>
    Wrap,

    /// <summary>The Text stays on one line however narrow it is, and draws each line break in its content as a space.</summary>
    SingleLine,
}
