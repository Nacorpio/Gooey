namespace Gooey.Commands;

/// <summary>The key strokes of a chord in a scope, as a span, so a table of <see cref="ScopedChord"/> is searched without making a <see cref="KeyChord"/>.</summary>
/// <param name="scope">The scope key, which is empty for the bindings that apply everywhere.</param>
/// <param name="strokes">The key strokes, in the order they were pressed.</param>
internal readonly ref struct ScopedStrokes(string scope, ReadOnlySpan<KeyStroke> strokes)
{
    /// <summary>Gets the scope key.</summary>
    public string Scope { get; } = scope;

    /// <summary>Gets the key strokes.</summary>
    public ReadOnlySpan<KeyStroke> Strokes { get; } = strokes;
}
