namespace Gooey;

/// <summary>A Strategy that decides where the lines of a Text may end, set with <see cref="Window.LineBreaker"/>. The built-in one is <see cref="UnicodeLineBreaker"/>.</summary>
/// <remarks>
/// <para>
/// Gooey asks for one place after another, from the start of a text or from a place the breaker reported before. It
/// never ends a line inside a grapheme cluster, such as an emoji sequence or a letter with its combining marks, so a
/// place inside one is passed over. A word that is wider than the Text on its own is broken between grapheme clusters
/// without asking.
/// </para>
/// <para>
/// A line break character at the end of the text before a mandatory place is not shaped.
/// </para>
/// <para>
/// A window keeps the lines it broke, so a breaker gives the same answers for the same text. To change an answer, set a
/// new breaker. A breaker that several windows share may be called on several threads, and one that allocates makes
/// every change of a Text allocate.
/// </para>
/// </remarks>
/// <example>
/// A breaker that ends lines after spaces only:
/// <code language="csharp">
/// public sealed class SpacesOnly : ILineBreaker
/// {
///     public LineBreak FindNextBreak(ReadOnlySpan&lt;char&gt; text, int start)
///     {
///         var space = text[start..].IndexOf(' ');
///
///         return new(space &lt; 0 ? text.Length : start + space + 1, false);
///     }
/// }
///
/// window.LineBreaker = new SpacesOnly();
/// </code>
/// </example>
public interface ILineBreaker
{
    /// <summary>Finds the first place after another where a line may or must end.</summary>
    /// <param name="text">The text, in logical order.</param>
    /// <param name="start">Where to look from, in UTF-16 code units: <c>0</c>, or a place this method reported for a text that began the same way. It is less than the length of the text.</param>
    /// <returns>The place, after <paramref name="start"/>. The length of the text when no line may end before it, mandatory when the text ends in a line break character.</returns>
    public LineBreak FindNextBreak(ReadOnlySpan<char> text, int start);

    /// <summary>Gets how far from the start of a text the places found before still hold, after only what follows an unchanged beginning changed.</summary>
    /// <param name="text">The new text.</param>
    /// <param name="unchangedLength">The number of UTF-16 code units at the start that are as they were.</param>
    /// <returns>A length from <c>0</c> to <paramref name="unchangedLength"/>: every place at or before it is still one. The default is <c>0</c>, which has every place found again.</returns>
    /// <remarks>
    /// <para>The longer the answer, the less of a growing text, such as a streamed reply, is looked through again.</para>
    /// </remarks>
    public int GetStableLength(ReadOnlySpan<char> text, int unchangedLength) => 0;
}
