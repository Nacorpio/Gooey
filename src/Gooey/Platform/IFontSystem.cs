using System.Diagnostics.CodeAnalysis;
using System.Text;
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
/// A font system does not fall back to other fonts itself: Gooey finds a missing glyph in what shaping gives, asks
/// <see cref="HasGlyph"/> which face has the character, and shapes that part with it (see <see cref="IFontFallbackStrategy"/>).
/// It says which faces are color fonts with <see cref="FontFace.HasColorGlyphs"/>, so emoji can be drawn in color, and a
/// face it calls one is one whose color glyphs the GPU backend can draw. The ink it measures for a color glyph holds
/// every layer of it.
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

    /// <summary>Gets whether a face has a glyph for a character, which Gooey asks to pick fallback fonts.</summary>
    /// <param name="face">The font face, from <see cref="TryFindFace"/>.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when the face has a glyph of its own for the character, rather than only the missing-glyph box, whose index is <c>0</c>.</returns>
    /// <exception cref="ArgumentException">The face was not found by this font system.</exception>
    public bool HasGlyph(FontFace face, Rune character);

    /// <summary>Shapes one line of text into glyphs placed from a pen position of zero on a baseline of zero.</summary>
    /// <param name="face">The font face, from <see cref="TryFindFace"/>.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="text">The text, in logical order.</param>
    /// <param name="glyphs">The destination, left to right; untouched when it is too short. A character the face lacks gives the glyph index <c>0</c>.</param>
    /// <param name="advance">The width of the line, in physical pixels.</param>
    /// <param name="ink">
    /// A rectangle that holds the outline of every glyph, from the same pen position and baseline, in physical pixels,
    /// which may reach outside the line, as italics and stacked marks do. It is empty when no glyph has an outline.
    /// </param>
    /// <returns>The number of glyphs, which is larger than <paramref name="glyphs"/> when it is too short to hold them.</returns>
    public int Shape(FontFace face, float size, ReadOnlySpan<char> text, Span<Glyph> glyphs, out float advance, out Rect ink);
}
