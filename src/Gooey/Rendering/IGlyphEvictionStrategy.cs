namespace Gooey.Rendering;

/// <summary>Decides which glyphs leave a full page of a Glyph Atlas to make room for a new one.</summary>
/// <remarks>
/// <para>
/// A backend asks the strategy only when a glyph finds no room, so a frame whose glyphs are in the atlas never calls
/// it. Glyphs leave in rows: the strategy picks adjacent rows of one page that together are tall enough, and none that
/// the pass being prepared draws from. A backend with several pages that may hold the glyph asks about each, and takes
/// the choice whose most recently drawn row is oldest.
/// </para>
/// <para>
/// A glyph that left is rasterized again when it is next drawn, so a choice affects only the time frames take, never
/// what they show. When the strategy picks nothing although the pass draws from rows, the backend draws what it has
/// prepared and asks again; when it picks nothing from pages no row of which is in use, the backend chooses as
/// <see cref="LeastRecentGlyphEvictionStrategy"/> does.
/// </para>
/// <para>
/// A backend calls its strategy on the render threads of its windows, so a strategy shared by several windows must be
/// safe to call from several threads.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// /// &lt;summary&gt;Evicts only rows that were not drawn in the last 60 passes.&lt;/summary&gt;
/// public sealed class PatientEviction : IGlyphEvictionStrategy
/// {
///     public bool TrySelectRows(ReadOnlySpan&lt;GlyphAtlasRow&gt; rows, int height, out int first, out int count) =>
///         LeastRecentGlyphEvictionStrategy.Default.TrySelectRows(rows, height, out first, out count)
///         &amp;&amp; rows[first].Age > 60;
/// }
///
/// var gpu = new Direct3D12Backend { GlyphEviction = new PatientEviction() };
/// </code>
/// </example>
public interface IGlyphEvictionStrategy
{
    /// <summary>Picks adjacent rows of a page whose glyphs leave it.</summary>
    /// <param name="rows">The rows of the page, from the top, which together cover it.</param>
    /// <param name="height">The height the rows picked must reach together, in pixels.</param>
    /// <param name="first">The index of the first row picked.</param>
    /// <param name="count">The number of rows picked.</param>
    /// <returns><see langword="false"/> to evict nothing from this page.</returns>
    public bool TrySelectRows(ReadOnlySpan<GlyphAtlasRow> rows, int height, out int first, out int count);
}
