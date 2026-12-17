using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Gooey.Components;

/// <summary>The Lucide icons (ISC license), drawn by the Lucide icon font that ships with the package.</summary>
/// <remarks>
/// <para>
/// The names are Lucide's own, such as <c>check</c>, <c>chevron-down</c> or <c>x</c>; Lucide's website lists them. The table
/// of names is read once, the first time a name is looked up. This is the set an <see cref="Icon"/> uses when the
/// Environment holds no other <see cref="IIconSet"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// if (LucideIconSet.Instance.TryGetGlyph("check", out var glyph))
///     Console.WriteLine(glyph.Length);   // 1: one character of the icon font.
/// </code>
/// </example>
public sealed class LucideIconSet : IIconSet
{
    /// <summary>The name of the resource that lists the icons, one <c>name hex-code-point</c> pair per line.</summary>
    private const string ResourceName = "Gooey.Components.lucide-names.txt";

    /// <summary>The glyph of each icon name, made the first time a name is looked up.</summary>
    private readonly Lazy<Dictionary<string, string>> _glyphs = new(Read);

    /// <summary>Gets the one instance of the set.</summary>
    public static LucideIconSet Instance { get; } = new();

    /// <summary>Gets the number of icons in the set.</summary>
    public int Count => _glyphs.Value.Count;

    /// <inheritdoc/>
    public bool TryGetGlyph(string name, [NotNullWhen(true)] out string? glyph)
    {
        ArgumentNullException.ThrowIfNull(name);

        return _glyphs.Value.TryGetValue(name, out glyph);
    }

    /// <summary>Reads the table of icons from the resource of the package.</summary>
    /// <returns>The glyph of each icon name.</returns>
    private static Dictionary<string, string> Read()
    {
        using var stream = typeof(LucideIconSet).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The package does not hold its resource '{ResourceName}'.");
        using var reader = new StreamReader(stream);

        var glyphs = new Dictionary<string, string>(StringComparer.Ordinal);
        while (reader.ReadLine() is { Length: > 0 } line)
        {
            var space = line.IndexOf(' ');
            glyphs[line[..space]] = char.ConvertFromUtf32(int.Parse(line.AsSpan(space + 1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
        }

        return glyphs;
    }
}
