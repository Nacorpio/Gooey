namespace Gooey.Commands;

/// <summary>A Key Binding: a key chord that invokes a Command by name, with optional arguments, in a scope.</summary>
/// <param name="Chord">The key chord that triggers the binding.</param>
/// <param name="Command">The name of the Command to invoke, such as <c>message.send</c>.</param>
/// <param name="Arguments">The arguments to invoke the Command with.</param>
/// <param name="Scope">The scope the binding applies in, such as <c>editor</c>, or <see langword="null"/> for a binding that applies everywhere.</param>
/// <param name="AllowInTextInput">Whether the binding is also taken while an Element that takes text has focus and the key is part of typing, such as <c>Enter</c> in a message box. The default is <see langword="false"/>.</param>
public sealed record KeyBinding(KeyChord Chord, string Command, CommandArguments Arguments, string? Scope = null, bool AllowInTextInput = false);
