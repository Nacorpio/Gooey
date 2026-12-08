namespace Gooey;

/// <summary>Adds the Theme and the Theme Variant to an <see cref="EnvironmentValues"/>.</summary>
/// <remarks>
/// <para>
/// The Environment holds a Theme as a <see cref="Signal{T}"/>, and so does it the Variant, because both can change while
/// the app runs. Only the Elements that follow a Token with <see cref="ComponentSetup.Watch{T}"/> and whose value
/// changes are updated when one is written. Pass a Signal to keep the right to write it, or pass a value for one that
/// never changes.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var variant = new Signal&lt;ThemeVariant&gt;(ThemeVariant.Light);
/// var environment = EnvironmentValues.Empty.WithTheme(theme).WithThemeVariant(variant);
///
/// variant.Value = ThemeVariant.Dark;   // The window restyles once.
/// </code>
/// </example>
public static class ThemeEnvironment
{
    extension(EnvironmentValues environment)
    {
        /// <summary>Makes a set that also holds a Theme that never changes.</summary>
        /// <param name="theme">The Theme. It hides the Theme of the set it is added to.</param>
        /// <returns>The new set. The set it is added to does not change.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="theme"/> is <see langword="null"/>.</exception>
        public EnvironmentValues WithTheme(Theme theme)
        {
            ArgumentNullException.ThrowIfNull(theme);

            return environment.With(new Signal<Theme>(theme));
        }

        /// <summary>Makes a set that also holds a Theme that the app can replace by writing a Signal.</summary>
        /// <param name="theme">The Signal that holds the Theme. It hides the Theme of the set it is added to.</param>
        /// <returns>The new set. The set it is added to does not change.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="theme"/> is <see langword="null"/>.</exception>
        public EnvironmentValues WithTheme(Signal<Theme> theme)
        {
            ArgumentNullException.ThrowIfNull(theme);

            return environment.With(theme);
        }

        /// <summary>Makes a set that also holds a Theme Variant that never changes.</summary>
        /// <param name="variant">The Variant. It hides the Variant of the set it is added to.</param>
        /// <returns>The new set. The set it is added to does not change.</returns>
        public EnvironmentValues WithThemeVariant(ThemeVariant variant) => environment.With(new Signal<ThemeVariant>(variant));

        /// <summary>Makes a set that also holds a Theme Variant that the app can switch by writing a Signal.</summary>
        /// <param name="variant">The Signal that holds the Variant. It hides the Variant of the set it is added to.</param>
        /// <returns>The new set. The set it is added to does not change.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="variant"/> is <see langword="null"/>.</exception>
        public EnvironmentValues WithThemeVariant(Signal<ThemeVariant> variant)
        {
            ArgumentNullException.ThrowIfNull(variant);

            return environment.With(variant);
        }

        /// <summary>Makes a set that also holds a Density that never changes.</summary>
        /// <param name="density">The Density. It hides the Density of the set it is added to.</param>
        /// <returns>The new set. The set it is added to does not change.</returns>
        public EnvironmentValues WithDensity(Density density) => environment.With(new Signal<Density>(density));

        /// <summary>Makes a set that also holds a Density that the app can switch by writing a Signal.</summary>
        /// <param name="density">The Signal that holds the Density. It hides the Density of the set it is added to.</param>
        /// <returns>The new set. The set it is added to does not change.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="density"/> is <see langword="null"/>.</exception>
        public EnvironmentValues WithDensity(Signal<Density> density)
        {
            ArgumentNullException.ThrowIfNull(density);

            return environment.With(density);
        }
    }
}
