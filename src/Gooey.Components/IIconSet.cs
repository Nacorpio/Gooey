using System.Diagnostics.CodeAnalysis;

namespace Gooey.Components;

/// <summary>The icons an <see cref="Icon"/> can draw: a way to turn an icon name into the text that draws it in the icon font.</summary>
/// <remarks>
/// <para>
/// The default set is <see cref="LucideIconSet"/>. An app or a Theme changes the set by replacing the <c>font.icon</c>
/// Token with the font of another set, and providing an implementation of this interface in the Environment that maps its
/// names to that font's glyphs. A set is read while a Component is mounted, so it must be thread-safe and fast.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var environment = EnvironmentValues.Empty.With&lt;IIconSet&gt;(new MyIconSet());
/// </code>
/// </example>
public interface IIconSet
{
    /// <summary>Finds the text that draws an icon in the icon font.</summary>
    /// <param name="name">The icon name, such as <c>check</c>.</param>
    /// <param name="glyph">The text, one character for each glyph, or <see langword="null"/> when the set has no icon of that name.</param>
    /// <returns><see langword="true"/> when the set has an icon named <paramref name="name"/>.</returns>
    public bool TryGetGlyph(string name, [NotNullWhen(true)] out string? glyph);
}
