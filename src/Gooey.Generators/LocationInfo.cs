using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Gooey.Generators;

/// <summary>A source location that, unlike <see cref="Location"/>, keeps no syntax tree alive.</summary>
/// <param name="FilePath">The path of the source file.</param>
/// <param name="Span">The span in the file.</param>
/// <param name="LineSpan">The lines and columns of the span.</param>
internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
    /// <summary>Copies a location.</summary>
    /// <param name="location">The location in a syntax tree.</param>
    /// <returns>The copy.</returns>
    public static LocationInfo From(Location location) =>
        new(location.SourceTree?.FilePath ?? "", location.SourceSpan, location.GetLineSpan().Span);

    /// <summary>Creates a <see cref="Location"/> for a diagnostic.</summary>
    /// <returns>The location.</returns>
    public Location ToLocation() => Location.Create(FilePath, Span, LineSpan);
}
