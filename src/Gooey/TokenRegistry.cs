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

    /// <summary>The text and background pairs a loaded Theme is checked for contrast. The array is replaced, never changed.</summary>
    private volatile ContrastPair[] _contrastPairs = [];

    /// <summary>The Tokens that follow Density, each with the position of the Token that is the least it may scale to, or <c>-1</c>. The array is replaced, never changed.</summary>
    private volatile (int Token, int Minimum)[] _scaled = [];

    /// <summary>Creates a registry with no Tokens and only the built-in Densities.</summary>
    public TokenRegistry() => Densities = new DensityRegistry(this);

    /// <summary>Gets the Densities that apps, Extensions and Themes registered, next to the built-in ones.</summary>
    public DensityRegistry Densities { get; }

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

    /// <summary>Gets the text and background pairs that a Theme loaded from JSON must keep above their minimum contrast.</summary>
    public IReadOnlyList<ContrastPair> ContrastPairs => _contrastPairs;

    /// <summary>Requires that a text Token keeps a minimum WCAG contrast with a background Token, in every Theme Variant of a Theme that is loaded.</summary>
    /// <param name="text">The Token that holds the text color.</param>
    /// <param name="background">The Token that holds the background color.</param>
    /// <param name="minimumRatio">The lowest contrast ratio, from <c>1</c> to <c>21</c>. The default is <c>4.5</c>, the WCAG AA minimum for normal text.</param>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> or <paramref name="background"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A Token was declared in another registry.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minimumRatio"/> is outside <c>1</c> to <c>21</c>.</exception>
    public void RequireContrast(Token<Color> text, Token<Color> background, double minimumRatio = 4.5)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentOutOfRangeException.ThrowIfLessThan(minimumRatio, 1d);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minimumRatio, 21d);

        if (IndexOf(text) < 0 || IndexOf(background) < 0)
            throw new ArgumentException($"The Tokens '{text.Name}' and '{background.Name}' must both be declared in this registry.", nameof(text));

        lock (_gate)
            _contrastPairs = [.. _contrastPairs, new ContrastPair(text, background, minimumRatio)];
    }

    /// <summary>Marks a Token so its value follows the Density: a Theme multiplies it by the multiplier of the Density, or sets it explicitly.</summary>
    /// <param name="token">The Token, such as a spacing or a control height.</param>
    /// <param name="minimum">The Token that holds the least the value may be scaled to, such as the hit target minimum, or <see langword="null"/> for no least value. It is not scaled itself.</param>
    /// <remarks>
    /// <para>
    /// Borders, focus rings and hit target minimums are not marked, so a Density never makes them smaller than they
    /// must be.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A Token was declared in another registry.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="token"/> is already marked.</exception>
    public void ScaleWithDensity(Token<float> token, Token<float>? minimum = null)
    {
        ArgumentNullException.ThrowIfNull(token);

        var index = IndexOf(token);
        var minimumIndex = minimum is null ? -1 : IndexOf(minimum);
        if (index < 0 || (minimum is not null && minimumIndex < 0))
            throw new ArgumentException($"The Token '{token.Name}' and its minimum must be declared in this registry.", nameof(token));

        lock (_gate)
        {
            foreach (var entry in _scaled)
            {
                if (entry.Token == index)
                    throw new InvalidOperationException($"The Token '{token.Name}' already follows Density.");
            }

            _scaled = [.. _scaled, (index, minimumIndex)];
        }
    }

    /// <summary>Finds whether a Token follows Density.</summary>
    /// <param name="index">The position of the Token.</param>
    /// <param name="minimum">The position of the Token that is the least value, or <c>-1</c>.</param>
    /// <returns><see langword="true"/> when the Token is marked.</returns>
    internal bool TryGetScaled(int index, out int minimum)
    {
        foreach (var entry in _scaled)
        {
            if (entry.Token == index)
            {
                minimum = entry.Minimum;

                return true;
            }
        }

        minimum = -1;

        return false;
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
