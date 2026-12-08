namespace Gooey.Input;

/// <summary>Maps a <see cref="Key"/> to the key name of a <c>KeyStroke</c> and back, so a key press can be compared with a Key Binding.</summary>
/// <remarks>
/// <para>
/// The name of a key is the name of its enum member, except <see cref="Key.D0"/> to <see cref="Key.D9"/>, which are
/// named <c>0</c> to <c>9</c>. Reading a name ignores case and also accepts the aliases <c>Esc</c>, <c>Return</c>,
/// <c>Del</c>, <c>Ins</c>, <c>PgUp</c>, <c>PgDn</c>, <c>Plus</c> (for <see cref="Key.Equals"/>) and <c>Grave</c>. Getting a
/// name allocates nothing. The modifier keys have names too, but a Key Binding cannot use one as its key.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var name = KeyNames.GetName(Key.D1);                  // "1"
/// var found = KeyNames.TryParse("pageup", out var key); // true, Key.PageUp
/// </code>
/// </example>
public static class KeyNames
{
    /// <summary>The name of each key, by the value of the key.</summary>
    private static readonly string[] _names = BuildNames();

    /// <summary>The lookup of keys by name, ignoring case, which reads text without making a string.</summary>
    private static readonly Dictionary<string, Key>.AlternateLookup<ReadOnlySpan<char>> _lookup = BuildKeys().GetAlternateLookup<ReadOnlySpan<char>>();

    /// <summary>Gets the name of a key, as <c>KeyStroke.Key</c> writes it.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The name, such as <c>S</c>, <c>Enter</c> or <c>F5</c>; <c>Unknown</c> for a value that is not a key of the set.</returns>
    public static string GetName(Key key) => (uint)key < (uint)_names.Length ? _names[(int)key] : "Unknown";

    /// <summary>Reads the name of a key.</summary>
    /// <param name="name">The name, in any case.</param>
    /// <param name="key">The key, or <see cref="Key.None"/> when <paramref name="name"/> names none.</param>
    /// <returns><see langword="true"/> when <paramref name="name"/> names a key.</returns>
    public static bool TryParse(ReadOnlySpan<char> name, out Key key)
    {
        if (_lookup.TryGetValue(name, out key))
            return true;

        key = Key.None;

        return false;
    }

    /// <summary>Writes the name of every key.</summary>
    /// <returns>The names, by the value of the key.</returns>
    private static string[] BuildNames()
    {
        var names = new string[(int)Key.Quote + 1];
        foreach (var key in Enum.GetValues<Key>())
            names[(int)key] = key is >= Key.D0 and <= Key.D9 ? ((char)('0' + (key - Key.D0))).ToString() : key.ToString();

        return names;
    }

    /// <summary>Makes the table of keys by name, with the aliases.</summary>
    /// <returns>The table.</returns>
    private static Dictionary<string, Key> BuildKeys()
    {
        var keys = new Dictionary<string, Key>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in Enum.GetValues<Key>())
        {
            if (key != Key.None)
                keys[_names[(int)key]] = key;
        }

        keys["Esc"] = Key.Escape;
        keys["Return"] = Key.Enter;
        keys["Del"] = Key.Delete;
        keys["Ins"] = Key.Insert;
        keys["PgUp"] = Key.PageUp;
        keys["PgDn"] = Key.PageDown;
        keys["Plus"] = Key.Equals;
        keys["Grave"] = Key.Backquote;

        return keys;
    }
}
