namespace Gooey;

/// <summary>A place where a line of a Text may end, as an <see cref="ILineBreaker"/> found it.</summary>
/// <param name="Index">The index of the UTF-16 code unit that would start the next line, or the length of the text at its end.</param>
/// <param name="IsMandatory">Whether the line must end there, because a line break character comes before it.</param>
public readonly record struct LineBreak(int Index, bool IsMandatory);
