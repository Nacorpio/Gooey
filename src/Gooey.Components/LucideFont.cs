using Gooey.Platform;

namespace Gooey.Components;

/// <summary>The Lucide icon font that ships with <c>Gooey.Components</c>, and where its file is.</summary>
/// <remarks>
/// <para>
/// The package copies <c>Fonts/lucide.ttf</c> and its ISC license beside the app. <see cref="Register"/> tells the font
/// system where the file is, so the family <see cref="Family"/> works without being installed. <see cref="Icon"/> calls
/// it when it is mounted, so an app rarely has to. An installed font of the same family takes precedence.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// LucideFont.Register();   // Optional: Icon does it too.
/// </code>
/// </example>
public static class LucideFont
{
    /// <summary>The family name of the font, which is also the default of the <c>font.icon</c> Token.</summary>
    public const string Family = "Lucide";

    /// <summary>Whether the file was looked for.</summary>
    private static bool _isRegistered;

    /// <summary>Gets the path where the package puts the font file: the <c>Fonts</c> folder beside the app.</summary>
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "Fonts", "lucide.ttf");

    /// <summary>Registers the font file with <see cref="FontFiles"/>, once, when the file exists.</summary>
    /// <returns><see langword="true"/> when the font file was found and registered; <see langword="false"/> when the app has no copy of it, in which case the font works only if it is installed.</returns>
    public static bool Register()
    {
        if (_isRegistered)
            return true;

        if (!File.Exists(FilePath))
            return false;

        FontFiles.Register(Family, FilePath);
        _isRegistered = true;

        return true;
    }
}
