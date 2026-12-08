namespace Gooey.Input;

/// <summary>A move of focus, as <see cref="Window.FocusChanged"/> reports it.</summary>
/// <param name="Previous">The Element that had focus, or <see langword="null"/> when none had. It can have been removed: see <see cref="Element.IsRemoved"/>.</param>
/// <param name="Current">The Element that has focus now, or <see langword="null"/> when none has.</param>
public readonly record struct FocusChange(Element? Previous, Element? Current);
