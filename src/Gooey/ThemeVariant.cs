namespace Gooey;

/// <summary>One version of a Theme for a display condition, such as light, dark or high contrast.</summary>
/// <remarks>
/// <para>
/// A Variant is named by a string, so a Theme or an Extension can define Variants beyond the three built-in ones. Two
/// Variants are the same when their names are. The default value is <see cref="Light"/>, so a Variant that was never
/// set is the one every Theme defines.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var theme = Theme.Create(registry)
///     .With(ThemeVariant.Light, surface, Color.White)
///     .With(ThemeVariant.Dark, surface, new Color(0.1f, 0.1f, 0.1f));
/// </code>
/// </example>
public readonly struct ThemeVariant : IEquatable<ThemeVariant>
{
    /// <summary>The name of the Variant, or <see langword="null"/> in a default value, which is light.</summary>
    private readonly string? _name;

    /// <summary>Creates a Variant with a name.</summary>
    /// <param name="name">The name, such as <c>dark</c>. It is compared exactly.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public ThemeVariant(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        _name = name;
    }

    /// <summary>Gets the Variant for a light display.</summary>
    public static ThemeVariant Light { get; } = new("light");

    /// <summary>Gets the Variant for a dark display.</summary>
    public static ThemeVariant Dark { get; } = new("dark");

    /// <summary>Gets the Variant for a display setting that asks for high contrast.</summary>
    public static ThemeVariant HighContrast { get; } = new("high-contrast");

    /// <summary>Gets the name of the Variant.</summary>
    public string Name => _name ?? "light";

    /// <summary>Checks whether two Variants have the same name.</summary>
    /// <param name="left">The first Variant.</param>
    /// <param name="right">The second Variant.</param>
    /// <returns><see langword="true"/> when the names are equal.</returns>
    public static bool operator ==(ThemeVariant left, ThemeVariant right) => left.Equals(right);

    /// <summary>Checks whether two Variants have different names.</summary>
    /// <param name="left">The first Variant.</param>
    /// <param name="right">The second Variant.</param>
    /// <returns><see langword="true"/> when the names are not equal.</returns>
    public static bool operator !=(ThemeVariant left, ThemeVariant right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(ThemeVariant other) => string.Equals(Name, other.Name, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ThemeVariant other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Name);

    /// <inheritdoc/>
    public override string ToString() => Name;
}
