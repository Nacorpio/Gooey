using Gooey.Platform;

namespace Gooey.Rendering;

/// <summary>One face of a font file, found by an <see cref="IFontSystem"/>, that text is shaped with and glyphs are rasterized from.</summary>
/// <remarks>
/// <para>
/// A font face is immutable and is shared by the UI thread, which shapes with it, and the render thread, which
/// rasterizes its glyphs, so an <see cref="IFontSystem"/> returns the same instance for the same family.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// if (fonts.TryFindFace("Segoe UI", out var face))
///     Console.WriteLine($"{face.Family} is {face.File.Path}");
/// </code>
/// </example>
public sealed class FontFace
{
    /// <summary>Creates a font face with its metrics.</summary>
    /// <param name="family">The family name it was found by.</param>
    /// <param name="file">The file and the index of the face within it.</param>
    /// <param name="unitsPerEm">The number of font units per em.</param>
    /// <param name="ascender">The distance from the baseline to the top of the line, in font units.</param>
    /// <param name="descender">The distance from the baseline to the bottom of the line, in font units, which is zero or negative.</param>
    /// <exception cref="ArgumentException"><paramref name="family"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitsPerEm"/> is not positive.</exception>
    public FontFace(string family, FontFile file, int unitsPerEm, int ascender, int descender)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitsPerEm);

        Family = family;
        File = file;
        UnitsPerEm = unitsPerEm;
        Ascender = ascender;
        Descender = descender;
    }

    /// <summary>Gets the family name the face was found by.</summary>
    public string Family { get; }

    /// <summary>Gets the font file and the index of the face within it.</summary>
    public FontFile File { get; }

    /// <summary>Gets the number of font units per em.</summary>
    public int UnitsPerEm { get; }

    /// <summary>Gets the distance from the baseline to the top of the line, in font units.</summary>
    public int Ascender { get; }

    /// <summary>Gets the distance from the baseline to the bottom of the line, in font units, which is zero or negative.</summary>
    public int Descender { get; }

    /// <summary>Gets whether the face is a color font, such as an emoji font, which draws pictures in their own colors. The default is <see langword="false"/>.</summary>
    /// <remarks>
    /// <para>
    /// Gooey draws a cluster that is shown as emoji with a color font of the Fallback Chain, even when the font of the
    /// Text has it in one color. A backend draws each glyph in color where the font has colors for it, and tinted with
    /// the Text color where it has none.
    /// </para>
    /// </remarks>
    public bool HasColorGlyphs { get; init; }

    /// <inheritdoc/>
    public override string ToString() => Family;
}
