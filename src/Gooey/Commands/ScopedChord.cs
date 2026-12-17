namespace Gooey.Commands;

/// <summary>A key chord in a scope, which keys the tables of a <see cref="KeyBindingSet"/>.</summary>
/// <param name="Scope">The scope key, which is empty for the bindings that apply everywhere.</param>
/// <param name="Chord">The key chord.</param>
internal readonly record struct ScopedChord(string Scope, KeyChord Chord);
