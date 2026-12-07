namespace Gooey;

/// <summary>A named theme value of one type, such as an accent color, a spacing step, a corner radius or a font.</summary>
/// <typeparam name="T">The type of the value, such as <see cref="Color"/>, <see cref="float"/> or <see cref="TimeSpan"/>.</typeparam>
/// <remarks>
/// <para>
/// A Token is declared once, with <see cref="TokenRegistry.Declare{T}"/>, and kept in a static field. Its name and type
/// are a public contract (ADR-0014): a Theme sets a Token by name, so renaming a Token breaks every custom Theme.
/// </para>
/// <para>
/// A Component reads a Token with <see cref="ComponentSetup.Read{T}"/>. Reading allocates nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// static readonly Token&lt;Color&gt; Accent = registry.Declare("color.accent", new Color(0.18f, 0.49f, 0.2f), "The color of the one accent.");
///
/// static Element Swatch(ComponentSetup setup, Rect bounds) => setup.AddBox(bounds, setup.Read(Accent));
/// </code>
/// </example>
public sealed class Token<T> : IToken
    where T : notnull
{
    /// <summary>Creates a Token.</summary>
    /// <param name="name">The name, already checked.</param>
    /// <param name="defaultValue">The value when no Theme sets the Token.</param>
    /// <param name="description">What the Token is for.</param>
    internal Token(string name, T defaultValue, string description)
    {
        Name = name;
        Default = defaultValue;
        Description = description;
    }

    /// <inheritdoc/>
    public string Name { get; }

    /// <summary>Gets the value the Token has when no Theme sets it.</summary>
    public T Default { get; }

    /// <inheritdoc/>
    public string Description { get; }

    /// <inheritdoc/>
    Type IToken.ValueType => typeof(T);

    /// <inheritdoc/>
    object IToken.DefaultValue => Default;
}
