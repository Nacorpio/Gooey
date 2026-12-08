namespace Gooey;

/// <summary>A named look of a Component, chosen by name, such as a Button's primary, secondary or danger.</summary>
/// <remarks>
/// <para>
/// A Component's author declares which Variants exist and exposes the well-known ones as static members, so the IDE
/// lists them and a typo does not compile. A Theme styles each Variant by setting the Tokens the Component's Part Styles
/// name for it, and can define more Variants than the Component exposes, because a Variant is only a name. Two Variants
/// are the same when their names are. The default value is <see cref="Default"/>, the Component's own look.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// public static class ButtonVariants
/// {
///     public static StyleVariant Danger { get; } = new("danger");
/// }
///
/// var styler = setup.Style(box, ButtonParts.Root, ButtonVariants.Danger);
/// </code>
/// </example>
public readonly struct StyleVariant : IEquatable<StyleVariant>
{
    /// <summary>The name of the Variant, or <see langword="null"/> in a default value, which is the default look.</summary>
    private readonly string? _name;

    /// <summary>Creates a Variant with a name.</summary>
    /// <param name="name">The name, such as <c>danger</c>. It is compared exactly.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public StyleVariant(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        _name = name;
    }

    /// <summary>Gets the Variant that is the Component's own look, which every Component has.</summary>
    public static StyleVariant Default { get; } = new("default");

    /// <summary>Gets the name of the Variant.</summary>
    public string Name => _name ?? "default";

    /// <summary>Checks whether two Variants have the same name.</summary>
    /// <param name="left">The first Variant.</param>
    /// <param name="right">The second Variant.</param>
    /// <returns><see langword="true"/> when the names are equal.</returns>
    public static bool operator ==(StyleVariant left, StyleVariant right) => left.Equals(right);

    /// <summary>Checks whether two Variants have different names.</summary>
    /// <param name="left">The first Variant.</param>
    /// <param name="right">The second Variant.</param>
    /// <returns><see langword="true"/> when the names are not equal.</returns>
    public static bool operator !=(StyleVariant left, StyleVariant right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(StyleVariant other) => string.Equals(Name, other.Name, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is StyleVariant other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Name);

    /// <inheritdoc/>
    public override string ToString() => Name;
}
