namespace Gooey;

/// <summary>A set of Token values that can inherit from a base Theme and override only some Tokens (ADR-0014).</summary>
/// <remarks>
/// <para>
/// A Theme never changes. <see cref="With{T}"/> and <see cref="Derive"/> make a new Theme and leave the first as it was,
/// so a Theme can be kept and shared freely.
/// </para>
/// <para>
/// A Theme is resolved once, when it is made: it keeps a flat table with one slot for each Token, with the values of
/// the base Theme already copied in. Reading a Token is an array read, with no search by name, and allocates nothing
/// (ADR-0005). A Token declared after a Theme was made reads its default from that Theme, and a Theme made later reads
/// what the new Gooey version defines.
/// </para>
/// <para>
/// An app gives a window its Theme by providing it in the Environment, as in the example. A Component reads Tokens with
/// <see cref="ComponentSetup.Read{T}"/>, which uses the nearest Theme and falls back to the Token's default when there
/// is none.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var registry = new TokenRegistry();
/// var accent = registry.Declare("color.accent", new Color(0.18f, 0.49f, 0.2f), "The color of the one accent.");
/// var radius = registry.Declare("radius.md", 6f, "The corner radius of most Components.");
///
/// var baseTheme = Theme.Create(registry);
/// var rounded = baseTheme.Derive().With(radius, 10f);
///
/// var environment = EnvironmentValues.Empty.With(rounded);
/// </code>
/// </example>
public sealed class Theme
{
    /// <summary>The registry whose Tokens the Theme holds values for.</summary>
    private readonly TokenRegistry _registry;

    /// <summary>The value of every Token that the Theme or a base Theme sets, by the position of the Token, and <see langword="null"/> where the Token takes its default.</summary>
    private readonly object?[] _values;

    /// <summary>Creates a Theme from its resolved values.</summary>
    /// <param name="registry">The registry whose Tokens the Theme holds values for.</param>
    /// <param name="baseTheme">The Theme this one inherits from, or <see langword="null"/>.</param>
    /// <param name="values">The resolved values, which the Theme owns.</param>
    private Theme(TokenRegistry registry, Theme? baseTheme, object?[] values)
    {
        _registry = registry;
        Base = baseTheme;
        _values = values;
    }

    /// <summary>Gets the Theme this one inherits from, or <see langword="null"/> for a Theme that every Token takes its default in.</summary>
    public Theme? Base { get; }

    /// <summary>Creates a Theme that sets no Token, so every Token has its default.</summary>
    /// <param name="registry">The registry whose Tokens the Theme can set.</param>
    /// <returns>The Theme.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/> is <see langword="null"/>.</exception>
    public static Theme Create(TokenRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        return new(registry, null, new object?[registry.Tokens.Count]);
    }

    /// <summary>Makes a Theme that inherits from this one and sets no Token itself.</summary>
    /// <returns>The new Theme, whose <see cref="Base"/> is this Theme.</returns>
    public Theme Derive() => new(_registry, this, Copy());

    /// <summary>Makes a Theme that sets one more Token.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value. It replaces the value this Theme had for the Token.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>. This Theme does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public Theme With<T>(Token<T> token, T value)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(value);

        VerifyOwns(token);
        var values = Copy();
        values[token.Index] = value;

        return new(_registry, Base, values);
    }

    /// <summary>Makes a Theme that sets one more Token, from a Token and a value whose types are only known when the program runs, as when a Theme is loaded from a file.</summary>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value, which must be of the Token's <see cref="IToken.ValueType"/>.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>. This Theme does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry, or <paramref name="value"/> is not of the type of the Token's value.</exception>
    public Theme With(IToken token, object value)
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(value);

        var index = _registry.IndexOf(token);
        if (index < 0)
            throw new ArgumentException($"The Token '{token.Name}' was not declared in the registry of this Theme.", nameof(token));

        if (!token.ValueType.IsInstanceOfType(value))
            throw new ArgumentException($"The Token '{token.Name}' holds a {token.ValueType.Name}, and the value is a {value.GetType().Name}.", nameof(value));

        var values = Copy();
        values[index] = value;

        return new(_registry, Base, values);
    }

    /// <summary>Reads the value of a Token in this Theme.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <returns>The value this Theme or a base Theme sets, or the Token's default when none does.</returns>
    /// <remarks>
    /// <para>
    /// Reading allocates nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public T Get<T>(Token<T> token)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        VerifyOwns(token);
        var index = token.Index;

        return index < _values.Length && _values[index] is { } value ? (T)value : token.Default;
    }

    /// <summary>Copies the resolved values into a table that is long enough for every Token declared so far.</summary>
    /// <returns>The new table.</returns>
    private object?[] Copy()
    {
        var values = new object?[Math.Max(_values.Length, _registry.Tokens.Count)];
        _values.CopyTo(values, 0);

        return values;
    }

    /// <summary>Checks that a Token was declared in the registry of this Theme.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    private void VerifyOwns<T>(Token<T> token)
        where T : notnull
    {
        if (!ReferenceEquals(token.Registry, _registry))
            throw new ArgumentException($"The Token '{token.Name}' was not declared in the registry of this Theme.", nameof(token));
    }
}
