namespace Gooey.Commands;

/// <summary>Compares scoped chords, and scoped strokes with them, so a lookup by the strokes just pressed allocates nothing.</summary>
internal sealed class ScopedChordComparer : IEqualityComparer<ScopedChord>, IAlternateEqualityComparer<ScopedStrokes, ScopedChord>
{
    /// <summary>The comparer, which holds no state.</summary>
    public static readonly ScopedChordComparer Instance = new();

    /// <inheritdoc/>
    public bool Equals(ScopedChord x, ScopedChord y) =>
        string.Equals(x.Scope, y.Scope, StringComparison.Ordinal) && x.Chord.Equals(y.Chord);

    /// <inheritdoc/>
    public int GetHashCode(ScopedChord obj) => Hash(obj.Scope, obj.Chord.AsSpan());

    /// <inheritdoc/>
    public bool Equals(ScopedStrokes alternate, ScopedChord other) =>
        string.Equals(alternate.Scope, other.Scope, StringComparison.Ordinal) && alternate.Strokes.SequenceEqual(other.Chord.AsSpan());

    /// <inheritdoc/>
    public int GetHashCode(ScopedStrokes alternate) => Hash(alternate.Scope, alternate.Strokes);

    /// <inheritdoc/>
    public ScopedChord Create(ScopedStrokes alternate) => new(alternate.Scope, new KeyChord(alternate.Strokes));

    /// <summary>Hashes a scope and strokes the same way whichever form holds them.</summary>
    /// <param name="scope">The scope key.</param>
    /// <param name="strokes">The key strokes.</param>
    /// <returns>The hash code.</returns>
    private static int Hash(string scope, ReadOnlySpan<KeyStroke> strokes)
    {
        var hash = new HashCode();
        hash.Add(scope, StringComparer.Ordinal);
        foreach (var stroke in strokes)
            hash.Add(stroke);

        return hash.ToHashCode();
    }
}
