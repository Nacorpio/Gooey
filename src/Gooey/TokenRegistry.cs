namespace Gooey;

/// <summary>Holds every Token that was declared, so a name is used once and a schema of all Tokens can be made.</summary>
/// <remarks>
/// <para>
/// Declaring happens once, at startup, usually in static fields. Reading <see cref="Tokens"/> takes no lock and
/// allocates nothing.
/// </para>
/// <para>
/// Names are lowercase and dotted, such as <c>color.accent</c> or <c>space.2</c>: segments of the letters <c>a</c> to
/// <c>z</c>, digits and hyphens, separated by single dots.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var registry = new TokenRegistry();
/// var radius = registry.Declare("radius.md", 6f, "The corner radius of most Components.");
/// </code>
/// </example>
public sealed class TokenRegistry
{
    /// <summary>Guards declaring.</summary>
    private readonly Lock _gate = new();

    /// <summary>The Tokens in the order they were declared. The array is replaced, never changed.</summary>
    private volatile IToken[] _tokens = [];

    /// <summary>Gets the Tokens in the order they were declared.</summary>
    /// <remarks>The list does not change; a Token declared later is in the list that is read after it.</remarks>
    public IReadOnlyList<IToken> Tokens => _tokens;

    /// <summary>Declares a Token.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="name">The name, in lowercase dotted form, such as <c>color.accent</c>.</param>
    /// <param name="defaultValue">The value the Token has when no Theme sets it.</param>
    /// <param name="description">What the Token is for, in one sentence.</param>
    /// <returns>The Token.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or not in lowercase dotted form, <paramref name="description"/> is empty, or the registry already holds a Token with that name.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="defaultValue"/> or <paramref name="description"/> is <see langword="null"/>.</exception>
    public Token<T> Declare<T>(string name, T defaultValue, string description)
        where T : notnull
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(defaultValue);
        ArgumentException.ThrowIfNullOrEmpty(description);

        if (!IsValidName(name))
            throw new ArgumentException($"The Token name '{name}' is not in lowercase dotted form, such as 'color.accent'.", nameof(name));

        lock (_gate)
        {
            foreach (var existing in _tokens)
            {
                if (existing.Name == name)
                    throw new ArgumentException($"A Token named '{name}' is already declared, as a {existing.ValueType.Name}.", nameof(name));
            }

            var token = new Token<T>(this, _tokens.Length, name, defaultValue, description);
            _tokens = [.. _tokens, token];

            return token;
        }
    }

    /// <summary>Finds the position of a Token in this registry.</summary>
    /// <param name="token">The Token.</param>
    /// <returns>The position from <c>0</c>, or <c>-1</c> when this registry did not declare <paramref name="token"/>.</returns>
    internal int IndexOf(IToken token)
    {
        var tokens = _tokens;
        for (var i = 0; i < tokens.Length; i++)
        {
            if (ReferenceEquals(tokens[i], token))
                return i;
        }

        return -1;
    }

    /// <summary>Checks that a name is in lowercase dotted form.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when every segment is not empty and holds only <c>a</c> to <c>z</c>, digits and hyphens.</returns>
    private static bool IsValidName(string name)
    {
        var segmentLength = 0;
        foreach (var c in name)
        {
            if (c == '.')
            {
                if (segmentLength == 0)
                    return false;

                segmentLength = 0;
            }
            else if (c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-')
                segmentLength++;
            else
                return false;
        }

        return segmentLength > 0;
    }
}
