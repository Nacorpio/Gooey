namespace Gooey;

/// <summary>Keeps a Signal at the value that a Token has in the Theme and Variant of an Environment.</summary>
/// <typeparam name="T">The type of the Token's value.</typeparam>
internal sealed class ThemeWatch<T>
    where T : notnull
{
    /// <summary>The Token.</summary>
    private readonly Token<T> _token;

    /// <summary>The Signal that holds the Theme, or <see langword="null"/> when the Environment holds none.</summary>
    private readonly Signal<Theme>? _theme;

    /// <summary>The Signal that holds the Variant, or <see langword="null"/> when the Environment holds none.</summary>
    private readonly Signal<ThemeVariant>? _variant;

    /// <summary>The Signal that holds the Density, or <see langword="null"/> when the Environment holds none.</summary>
    private readonly Signal<Density>? _density;

    /// <summary>Creates a watch that holds the current value of a Token.</summary>
    /// <param name="token">The Token.</param>
    /// <param name="theme">The Signal that holds the Theme, or <see langword="null"/>.</param>
    /// <param name="variant">The Signal that holds the Variant, or <see langword="null"/>.</param>
    /// <param name="density">The Signal that holds the Density, or <see langword="null"/>.</param>
    public ThemeWatch(Token<T> token, Signal<Theme>? theme, Signal<ThemeVariant>? variant, Signal<Density>? density = null)
    {
        _density = density;
        _token = token;
        _theme = theme;
        _variant = variant;
        Value = new(Current(token, theme, variant, density));
    }

    /// <summary>Gets the Signal that holds the value of the Token.</summary>
    public Signal<T> Value { get; }

    /// <summary>Reads a Token in the given Theme and Variant.</summary>
    /// <param name="token">The Token.</param>
    /// <param name="theme">The Signal that holds the Theme, or <see langword="null"/>.</param>
    /// <param name="variant">The Signal that holds the Variant, or <see langword="null"/>.</param>
    /// <param name="density">The Signal that holds the Density, or <see langword="null"/> for normal.</param>
    /// <returns>The value of the Token, or its default when there is no Theme.</returns>
    public static T Current(Token<T> token, Signal<Theme>? theme, Signal<ThemeVariant>? variant, Signal<Density>? density = null)
    {
        if (theme is null)
            return token.Default;

        return theme.Value.Get(token, variant is null ? ThemeVariant.Light : variant.Value, density is null ? Density.Normal : density.Value);
    }

    /// <summary>Subscribes the watch to its Theme and Variant, so the Signal follows them.</summary>
    public void Follow()
    {
        _theme?.Subscribe(this, static (watch, _) => watch.Refresh());
        _variant?.Subscribe(this, static (watch, _) => watch.Refresh());
        _density?.Subscribe(this, static (watch, _) => watch.Refresh());
    }

    /// <summary>Writes the current value to the Signal, which does nothing when it did not change.</summary>
    private void Refresh() => Value.Value = Current(_token, _theme, _variant, _density);
}
