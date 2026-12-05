using Gooey.Rendering;

namespace Gooey;

/// <summary>A fixed list of font families, tried in order for characters the font of a Text lacks, which is how Gooey falls back by default.</summary>
/// <remarks>
/// <para>
/// Gooey resolves fallback from this list and the operating system's font list, never from the operating system's own
/// fallback, so text falls back the same way on every platform that has the same fonts (ADR-0020).
/// </para>
/// <para>
/// Emoji take the first color font of the chain, even where an earlier family has them in one color, so the place of
/// <c>Segoe UI Emoji</c> in <see cref="Default"/> matters only to characters shown as text.
/// </para>
/// <para>
/// <see cref="Default"/> names fonts of Windows. Han characters are shared by Chinese, Japanese and Korean but drawn
/// differently in each; the default draws them in their Simplified Chinese forms, so an app for another language puts
/// its own font first.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// window.FontFallback = new FontFallbackChain(["Yu Gothic", .. FontFallbackChain.Default.Families]);
/// </code>
/// </example>
public sealed class FontFallbackChain : IFontFallbackStrategy
{
    /// <summary>The families, in the order they are tried.</summary>
    private readonly string[] _families;

    /// <summary>Creates a chain that tries families in the order given.</summary>
    /// <param name="families">The family names, the preferred one first. An empty list turns fallback off.</param>
    /// <exception cref="ArgumentNullException"><paramref name="families"/> or one of its names is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A family name is empty.</exception>
    public FontFallbackChain(IEnumerable<string> families)
    {
        ArgumentNullException.ThrowIfNull(families);

        _families = [.. families];
        foreach (var family in _families)
            ArgumentException.ThrowIfNullOrEmpty(family, nameof(families));

        Families = Array.AsReadOnly(_families);
    }

    /// <summary>Gets the chain every window starts with.</summary>
    public static FontFallbackChain Default { get; } = new(
    [
        "Segoe UI", "Segoe UI Symbol", "Segoe UI Emoji",
        "Microsoft YaHei", "Yu Gothic", "MS Gothic", "Malgun Gothic", "Microsoft JhengHei", "SimSun", "SimSun-ExtB", "MingLiU-ExtB",
        "Nirmala UI", "Leelawadee UI", "Ebrima", "Gadugi", "Myanmar Text", "Mongolian Baiti", "Microsoft Himalaya", "MV Boli",
        "Javanese Text", "Microsoft Yi Baiti", "Microsoft Tai Le", "Microsoft New Tai Lue", "Microsoft PhagsPa",
        "Segoe UI Historic", "Cambria Math",
    ]);

    /// <summary>Gets the family names, in the order they are tried.</summary>
    public IReadOnlyList<string> Families { get; }

    /// <inheritdoc/>
    public IReadOnlyList<string> SelectFamilies(ReadOnlySpan<char> cluster, FontFace face) => Families;
}
