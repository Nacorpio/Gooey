using System.Diagnostics.CodeAnalysis;
using Gooey.Rendering;

namespace Gooey.Platform;

/// <summary>The fonts of the operating system, and the shaper that turns text into positioned glyphs with them.</summary>
/// <remarks>
/// <para>
/// Each platform package implements this interface: it finds fonts through the operating system and shapes with
/// HarfBuzz (ADR-0020), so text lays out the same on every platform that has the same fonts. An app may replace it
/// through its <see cref="IPlatform"/>, for example to ship its own fonts.
/// </para>
/// <para>
/// Windows call it on their UI threads, so an implementation shared by several windows must be thread-safe.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// if (fonts.TryFindFace("Segoe UI", out var face))
/// {
///     var glyphs = new Glyph[16];
///     var count = fonts.Shape(face, 16f, "Hello", glyphs, out var advance, out var ink);
/// }
/// </code>
/// </example>
public interface IFontSystem
{
    /// <summary>Finds the regular face of an installed font family.</summary>
    /// <param name="family">The family name, such as <c>Segoe UI</c>.</param>
    /// <param name="face">The face, the same instance for every call with the same family; <see langword="null"/> when none was found.</param>
    /// <returns><see langword="true"/> when the family is installed.</returns>
    public bool TryFindFace(string family, [NotNullWhen(true)] out FontFace? face);

    /// <summary>Shapes one line of text into glyphs placed from a pen position of zero on a baseline of zero.</summary>
    /// <param name="face">The font face, from <see cref="TryFindFace"/>.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="text">The text, in logical order.</param>
    /// <param name="glyphs">The destination, left to right; untouched when it is too short.</param>
    /// <param name="advance">The width of the line, in physical pixels.</param>
    /// <param name="ink">
    /// A rectangle that holds the outline of every glyph, from the same pen position and baseline, in physical pixels,
    /// which may reach outside the line, as italics and stacked marks do. It is empty when no glyph has an outline.
    /// </param>
    /// <returns>The number of glyphs, which is larger than <paramref name="glyphs"/> when it is too short to hold them.</returns>
    public int Shape(FontFace face, float size, ReadOnlySpan<char> text, Span<Glyph> glyphs, out float advance, out Rect ink);
}
