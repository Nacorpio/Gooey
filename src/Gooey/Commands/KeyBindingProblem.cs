namespace Gooey.Commands;

/// <summary>A problem found in a set of Key Bindings, such as a binding to a Command that is not registered.</summary>
/// <param name="Kind">The kind of problem.</param>
/// <param name="Message">A message that names the chord and the Command involved.</param>
/// <param name="Binding">The binding with the problem, or <see langword="null"/> when the entry could not be read as a binding.</param>
public sealed record KeyBindingProblem(KeyBindingProblemKind Kind, string Message, KeyBinding? Binding);
