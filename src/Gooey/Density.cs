namespace Gooey;

/// <summary>How much space the UI uses between and inside Elements, chosen by the user for the whole app or one subtree without changing text size.</summary>
/// <remarks>
/// <para>
/// A Density is named by a string. <see cref="Compact"/>, <see cref="Normal"/> and <see cref="Roomy"/> are built in. Two
/// Densities are the same when their names are. The default value is <see cref="Normal"/>, so a Density that was never
/// set is the one the Tokens are written for.
/// </para>
/// <para>
/// A Density changes only the Tokens that are marked with <see cref="TokenRegistry.ScaleWithDensity"/>, such as spacing
/// and control heights. A Component chooses which of its metrics follow Density by reading those Tokens, and reads
/// borders, focus rings and hit target minimums through Tokens that are not marked. A Theme sets how a Density
/// changes the marked Tokens, with <see cref="Theme.WithDensityScale"/> or with explicit values.
/// </para>
/// <para>
/// An app chooses its Density with <see cref="ThemeEnvironment.WithDensity(EnvironmentValues, Signal{Density})"/>, and a
/// subtree with <see cref="ComponentSetup.ProvideDensity"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var density = new Signal&lt;Density&gt;(Density.Normal);
/// var environment = EnvironmentValues.Empty.WithTheme(theme).WithDensity(density);
///
/// density.Value = Density.Compact;   // Every Element that follows a spacing Token moves, in one layout.
/// </code>
/// </example>
public readonly struct Density : IEquatable<Density>
{
    /// <summary>The name of the Density, or <see langword="null"/> in a default value, which is normal.</summary>
    private readonly string? _name;

    /// <summary>Creates a Density with a name.</summary>
    /// <param name="name">The name, such as <c>compact</c>. It is stored in user settings, so it does not change between versions.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    public Density(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        _name = name;
    }

    /// <summary>Gets the Density that uses less space, so more fits on the screen.</summary>
    public static Density Compact { get; } = new("compact");

    /// <summary>Gets the Density the Tokens are written for. It is the default.</summary>
    public static Density Normal { get; } = new("normal");

    /// <summary>Gets the Density that uses more space.</summary>
    public static Density Roomy { get; } = new("roomy");

    /// <summary>Gets the name of the Density.</summary>
    public string Name => _name ?? "normal";

    /// <summary>Gets the multiplier of a Density when no Theme sets one: <c>0.75</c> for compact, <c>1.25</c> for roomy and <c>1</c> for every other.</summary>
    /// <param name="density">The Density.</param>
    /// <returns>The multiplier.</returns>
    internal static float DefaultScale(Density density) => density == Compact ? 0.75f : density == Roomy ? 1.25f : 1f;

    /// <summary>Compares two Densities.</summary>
    /// <param name="left">The first Density.</param>
    /// <param name="right">The second Density.</param>
    /// <returns><see langword="true"/> when the names are equal.</returns>
    public static bool operator ==(Density left, Density right) => left.Equals(right);

    /// <summary>Compares two Densities.</summary>
    /// <param name="left">The first Density.</param>
    /// <param name="right">The second Density.</param>
    /// <returns><see langword="true"/> when the names are not equal.</returns>
    public static bool operator !=(Density left, Density right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(Density other) => string.Equals(Name, other.Name, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Density other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Name);

    /// <inheritdoc/>
    public override string ToString() => Name;
}
