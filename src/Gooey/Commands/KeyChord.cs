using System.Diagnostics.CodeAnalysis;

namespace Gooey.Commands;

/// <summary>The key strokes that trigger a Key Binding, pressed one after another, such as <c>Ctrl+K Ctrl+S</c>.</summary>
/// <remarks>
/// <para>A chord of one stroke is an ordinary shortcut. A chord of several strokes is written with the strokes separated by spaces, and the keyboard waits for the next stroke while the strokes pressed so far are the start of a chord.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var saveAll = KeyChord.Parse("Ctrl+K Ctrl+S");
/// var strokes = saveAll.Strokes.Count; // 2
/// </code>
/// </example>
public sealed class KeyChord : IEquatable<KeyChord>
{
    /// <summary>The key strokes, in the order they are pressed.</summary>
    private readonly KeyStroke[] _strokes;

    /// <summary>Creates a chord of the given key strokes.</summary>
    /// <param name="strokes">The key strokes, in the order they are pressed.</param>
    /// <exception cref="ArgumentException"><paramref name="strokes"/> is empty, or a stroke has no key.</exception>
    public KeyChord(params ReadOnlySpan<KeyStroke> strokes)
    {
        if (strokes.IsEmpty)
            throw new ArgumentException("A key chord needs at least one key stroke.", nameof(strokes));

        foreach (var stroke in strokes)
        {
            if (string.IsNullOrEmpty(stroke.Key))
                throw new ArgumentException("Every key stroke of a key chord needs a key.", nameof(strokes));
        }

        _strokes = strokes.ToArray();
    }

    /// <summary>Gets the key strokes, in the order they are pressed.</summary>
    public IReadOnlyList<KeyStroke> Strokes => _strokes;

    /// <summary>Gets the key strokes as a span, to compare without allocating.</summary>
    /// <returns>The key strokes, in the order they are pressed.</returns>
    internal ReadOnlySpan<KeyStroke> AsSpan() => _strokes;

    /// <summary>Parses a chord written as key strokes separated by spaces, such as <c>Ctrl+K Ctrl+S</c>.</summary>
    /// <param name="text">The chord.</param>
    /// <returns>The chord.</returns>
    /// <exception cref="FormatException"><paramref name="text"/> is not a valid key chord.</exception>
    public static KeyChord Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return TryParse(text, out var chord)
            ? chord
            : throw new FormatException($"'{text}' is not a valid key chord.");
    }

    /// <summary>Parses a chord written as key strokes separated by spaces, such as <c>Ctrl+K Ctrl+S</c>.</summary>
    /// <param name="text">The chord.</param>
    /// <param name="chord">The chord, or <see langword="null"/> when <paramref name="text"/> is not a valid key chord.</param>
    /// <returns><see langword="true"/> when <paramref name="text"/> is a valid key chord.</returns>
    public static bool TryParse(string? text, [NotNullWhen(true)] out KeyChord? chord)
    {
        chord = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var strokes = new KeyStroke[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!KeyStroke.TryParse(parts[i], out strokes[i]))
                return false;
        }

        chord = new(strokes);

        return true;
    }

    /// <summary>Checks whether this chord is the start of a longer chord.</summary>
    /// <param name="other">The longer chord.</param>
    /// <returns><see langword="true"/> when <paramref name="other"/> has more strokes and begins with every stroke of this chord.</returns>
    public bool IsPrefixOf(KeyChord other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return _strokes.Length < other._strokes.Length && other._strokes.AsSpan().StartsWith(_strokes);
    }

    /// <inheritdoc/>
    public bool Equals(KeyChord? other) => other is not null && _strokes.AsSpan().SequenceEqual(other._strokes);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as KeyChord);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var stroke in _strokes)
            hash.Add(stroke);

        return hash.ToHashCode();
    }

    /// <summary>Writes the chord as its key strokes separated by spaces.</summary>
    /// <returns>The chord, such as <c>Ctrl+K Ctrl+S</c>.</returns>
    public override string ToString() => string.Join(' ', _strokes);
}
