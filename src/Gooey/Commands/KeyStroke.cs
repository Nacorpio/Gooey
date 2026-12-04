namespace Gooey.Commands;

/// <summary>One key pressed with the modifier keys held down at that moment, such as <c>Ctrl+Shift+P</c>.</summary>
/// <remarks>
/// <para>Key names compare without regard to case, so <c>ctrl+k</c> and <c>Ctrl+K</c> are the same stroke.</para>
/// </remarks>
/// <param name="Modifiers">The modifier keys held down.</param>
/// <param name="Key">The name of the key, such as <c>K</c>, <c>Enter</c> or <c>F5</c>.</param>
public readonly record struct KeyStroke(KeyModifiers Modifiers, string Key)
{
    /// <summary>Parses a key stroke written as modifiers and a key joined by <c>+</c>, such as <c>Ctrl+Shift+P</c>.</summary>
    /// <param name="text">The key stroke, with modifiers in any order and any case.</param>
    /// <param name="stroke">The key stroke, or the default when <paramref name="text"/> is not a valid key stroke.</param>
    /// <returns><see langword="true"/> when <paramref name="text"/> is a valid key stroke.</returns>
    public static bool TryParse(ReadOnlySpan<char> text, out KeyStroke stroke)
    {
        stroke = default;
        var modifiers = KeyModifiers.None;

        while (true)
        {
            // A trailing "+" after a separator is the plus key itself, as in "Ctrl++".
            var separator = text.Length > 1 ? text[..^1].IndexOf('+') : -1;
            if (separator < 0)
                break;

            if (!TryParseModifier(text[..separator], out var modifier) || (modifiers & modifier) != 0)
                return false;

            modifiers |= modifier;
            text = text[(separator + 1)..];
        }

        if (text.IsEmpty || text.ContainsAny(' ', '\t') || (text.Length > 1 && text.Contains('+')) || TryParseModifier(text, out _))
            return false;

        var key = text.Length == 1 ? text.ToString().ToUpperInvariant() : text.ToString();
        stroke = new(modifiers, key);

        return true;
    }

    /// <inheritdoc/>
    public bool Equals(KeyStroke other) =>
        Modifiers == other.Modifiers && string.Equals(Key, other.Key, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(Modifiers, Key is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(Key));

    /// <summary>Writes the key stroke with its modifiers in the order <c>Ctrl</c>, <c>Alt</c>, <c>Shift</c>, <c>Meta</c>.</summary>
    /// <returns>The key stroke, such as <c>Ctrl+Shift+P</c>.</returns>
    public override string ToString()
    {
        var prefix = string.Concat(
            (Modifiers & KeyModifiers.Ctrl) != 0 ? "Ctrl+" : "",
            (Modifiers & KeyModifiers.Alt) != 0 ? "Alt+" : "",
            (Modifiers & KeyModifiers.Shift) != 0 ? "Shift+" : "",
            (Modifiers & KeyModifiers.Meta) != 0 ? "Meta+" : "");

        return prefix + Key;
    }

    /// <summary>Reads one modifier name.</summary>
    /// <param name="text">The modifier name, in any case.</param>
    /// <param name="modifier">The modifier, or <see cref="KeyModifiers.None"/> when the name is not one.</param>
    /// <returns><see langword="true"/> when <paramref name="text"/> names a modifier key.</returns>
    private static bool TryParseModifier(ReadOnlySpan<char> text, out KeyModifiers modifier)
    {
        modifier = text switch
        {
            _ when text.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) => KeyModifiers.Ctrl,
            _ when text.Equals("Control", StringComparison.OrdinalIgnoreCase) => KeyModifiers.Ctrl,
            _ when text.Equals("Alt", StringComparison.OrdinalIgnoreCase) => KeyModifiers.Alt,
            _ when text.Equals("Shift", StringComparison.OrdinalIgnoreCase) => KeyModifiers.Shift,
            _ when text.Equals("Meta", StringComparison.OrdinalIgnoreCase) => KeyModifiers.Meta,
            _ when text.Equals("Win", StringComparison.OrdinalIgnoreCase) => KeyModifiers.Meta,
            _ when text.Equals("Cmd", StringComparison.OrdinalIgnoreCase) => KeyModifiers.Meta,
            _ => KeyModifiers.None,
        };

        return modifier != KeyModifiers.None;
    }
}
