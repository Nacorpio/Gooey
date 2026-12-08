using System.Reflection;

namespace Gooey.Components;

/// <summary>The built-in Gooey Theme that every built-in Component is styled by and that other Themes inherit from (ADR-0014).</summary>
/// <remarks>
/// <para>
/// The Gooey Theme is neutral and dense: muted surfaces, one accent color, thin borders, small radii and a strong focus
/// ring. It is the same on every operating system, and it defines light, dark and high-contrast Theme Variants.
/// </para>
/// <para>
/// It is data. Its colors are a JSON file that ships with the package and is loaded by the same <see cref="ThemeLoader"/>
/// that loads any Theme, so it passes the same validation, including the contrast of every text and background pair.
/// The other Tokens (spacing, sizes, radii, fonts, motion) have their values as defaults in <see cref="GooeyTokens"/>.
/// </para>
/// <para>
/// A custom Theme inherits from it with <see cref="Theme.Derive"/> and sets only the Tokens it changes, or names
/// <c>"gooey"</c> as its <c>base</c> in a Theme file.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var forest = GooeyTheme.Theme.Derive().With(GooeyTokens.Accent, new Color(0.18f, 0.49f, 0.2f));
///
/// var environment = EnvironmentValues.Empty.WithTheme(forest);
/// </code>
/// </example>
public static class GooeyTheme
{
    /// <summary>The name that the Gooey Theme has, and that a Theme file gives as its <c>base</c>.</summary>
    public const string Name = "gooey";

    /// <summary>The name of the file's resource in the package.</summary>
    private const string ResourceName = "Gooey.Components.GooeyTheme.json";

    /// <summary>The loaded Theme, made the first time it is read.</summary>
    private static readonly Lazy<Theme> _theme = new(Create);

    /// <summary>Gets the Gooey Theme.</summary>
    /// <remarks>
    /// <para>It is made once, the first time it is read, and never changes. Should the file be invalid, which a test of the package prevents, the problems are reported through <see cref="StyleDiagnostics"/> and every Token has its default, which is its light value.</para>
    /// </remarks>
    public static Theme Theme => _theme.Value;

    /// <summary>Gets the JSON of the Gooey Theme, as a starting point for a custom Theme file.</summary>
    /// <returns>The text of the file, with its comments.</returns>
    public static string ReadJson()
    {
        using var stream = typeof(GooeyTheme).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The package does not hold its resource '{ResourceName}'.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    /// <summary>Loads the Gooey Theme file again and checks it.</summary>
    /// <returns>The result, whose <see cref="ThemeLoadResult.Messages"/> lists every problem.</returns>
    public static ThemeLoadResult Load() => new ThemeLoader(GooeyTokens.Registry).Load(ReadJson());

    /// <summary>Makes the Theme from the file.</summary>
    /// <returns>The Theme.</returns>
    private static Theme Create() => Load().Theme;
}
