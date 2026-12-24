namespace Gooey;

/// <summary>A Density as data: a stable name, a display name, the Density it is based on, and a scale or explicit Token values.</summary>
/// <remarks>
/// <para>
/// A Theme that does not know the Density resolves it through <see cref="BasedOn"/> and <see cref="Scale"/>, so every
/// Theme works with every registered Density. <see cref="Overrides"/> win over the scale for the Tokens they name.
/// </para>
/// <para>
/// The name is stored in user settings, so it does not change between versions.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var definition = new DensityDefinition("ultra-compact", "Ultra compact")
/// {
///     BasedOn = Density.Compact,
///     Scale = 0.6f,
///     Overrides = { ["size.row"] = 18f },
/// };
///
/// var registration = registry.Densities.Register(definition);
/// </code>
/// </example>
public sealed class DensityDefinition
{
    /// <summary>Creates a definition that is based on normal, with no scale and no Token values.</summary>
    /// <param name="name">The stable name, in lowercase letters, digits and hyphens, such as <c>ultra-compact</c>.</param>
    /// <param name="displayName">The name shown to the user, such as <c>Ultra compact</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="displayName"/> is <see langword="null"/>.</exception>
    public DensityDefinition(string name, string displayName)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(displayName);

        Name = name;
        DisplayName = displayName;
    }

    /// <summary>Gets the stable name.</summary>
    public string Name { get; }

    /// <summary>Gets the name shown to the user.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the Density this one is based on. The default is normal.</summary>
    public Density BasedOn { get; init; } = Density.Normal;

    /// <summary>Gets the multiplier on the base Density's values for the Tokens that follow Density, or <see langword="null"/> for the base's values. The default is <see langword="null"/>.</summary>
    public float? Scale { get; init; }

    /// <summary>Gets the explicit values, by Token name, that replace the scaled ones. A number of another type is converted for a Token of floating point numbers.</summary>
    public Dictionary<string, object> Overrides { get; } = [];
}
