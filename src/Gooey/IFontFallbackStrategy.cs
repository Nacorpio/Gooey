using Gooey.Rendering;

namespace Gooey;

/// <summary>A Strategy that decides which font families Gooey tries for characters the font of a Text lacks, set with <see cref="Window.FontFallback"/>.</summary>
/// <remarks>
/// <para>
/// Gooey asks about clusters the font lacks, and about clusters shown as emoji when the font is not a color font. It
/// draws a grapheme cluster, such as a letter with its combining marks or an emoji made of several code points, with the
/// first family of the answer that is installed and has every character of the cluster. When none has them all, the
/// first font that has the first character of the cluster draws it, and when no font has that either, the font of the
/// Text draws its missing-glyph box.
/// </para>
/// <para>
/// A cluster shown as emoji, such as one that is an emoji by default or is followed by the emoji variation selector,
/// takes the first color font of the answer that has it, before any font that has it in one color, including the font of
/// the Text (see <see cref="FontFace.HasColorGlyphs"/>). A strategy that answers with no color font leaves emoji where
/// they would otherwise be drawn.
/// </para>
/// <para>
/// A window keeps what it found for a character, so a strategy gives the same families for the same cluster and font.
/// To change an answer, set a new strategy. A strategy that several windows share may be called on several threads.
/// </para>
/// <para>
/// A strategy that allocates in <see cref="SelectFamilies"/> makes reshaping text with fallback characters allocate,
/// so return a list that was made before.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// public sealed class JapaneseFirst : IFontFallbackStrategy
/// {
///     private static readonly string[] _families = ["Yu Gothic", .. FontFallbackChain.Default.Families];
///
///     public IReadOnlyList&lt;string&gt; SelectFamilies(ReadOnlySpan&lt;char&gt; cluster, FontFace face) =&gt; _families;
/// }
///
/// window.FontFallback = new JapaneseFirst();
/// </code>
/// </example>
public interface IFontFallbackStrategy
{
    /// <summary>Chooses the font families to try, in order, for a grapheme cluster the font of a Text lacks, or an emoji its font cannot draw in color.</summary>
    /// <param name="cluster">The grapheme cluster, in UTF-16.</param>
    /// <param name="face">The font face of the Text.</param>
    /// <returns>The family names, such as <c>Segoe UI Symbol</c>, the preferred one first. Families that are not installed are skipped.</returns>
    public IReadOnlyList<string> SelectFamilies(ReadOnlySpan<char> cluster, FontFace face);
}
