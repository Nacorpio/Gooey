using System.Diagnostics.CodeAnalysis;

namespace Gooey.Platform;

/// <summary>The font files an app or a package ships, by family name, which a font system opens when the operating system has no such family.</summary>
/// <remarks>
/// <para>
/// A package that draws with its own font, such as the icon font of <c>Gooey.Components</c>, registers the file of the
/// font here, so the font works without being installed. A font system consults the registry only for a family that the
/// operating system does not have, so an installed family always wins. The registry is process-wide and thread-safe.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// FontFiles.Register("Lucide", Path.Combine(AppContext.BaseDirectory, "Fonts", "lucide.ttf"));
/// </code>
/// </example>
public static class FontFiles
{
    /// <summary>Guards <see cref="_files"/>.</summary>
    private static readonly Lock _gate = new();

    /// <summary>The registered files, by family name, compared without regard to case.</summary>
    private static readonly Dictionary<string, FontFile> _files = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Registers the file of a font family, replacing an earlier registration of the same family.</summary>
    /// <param name="family">The family name, such as <c>Lucide</c>.</param>
    /// <param name="path">The full path of the font file.</param>
    /// <param name="faceIndex">The index of the face within the file, which is <c>0</c> unless the file is a collection.</param>
    /// <exception cref="ArgumentException"><paramref name="family"/> or <paramref name="path"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="family"/> or <paramref name="path"/> is <see langword="null"/>.</exception>
    public static void Register(string family, string path, int faceIndex = 0)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);
        ArgumentException.ThrowIfNullOrEmpty(path);

        lock (_gate)
            _files[family] = new FontFile(path, faceIndex);
    }

    /// <summary>Finds the registered file of a family.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="file">The file, or the default value when none is registered.</param>
    /// <returns><see langword="true"/> when a file is registered for <paramref name="family"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="family"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="family"/> is <see langword="null"/>.</exception>
    public static bool TryGet(string family, [NotNullWhen(true)] out FontFile? file)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);

        lock (_gate)
        {
            if (_files.TryGetValue(family, out var found))
            {
                file = found;

                return true;
            }
        }

        file = null;

        return false;
    }
}
