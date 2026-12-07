namespace Gooey;

/// <summary>Makes a scoped Theme again each time the enclosing Theme is replaced.</summary>
/// <param name="scope">The function that makes the scoped Theme from the enclosing one.</param>
/// <param name="scoped">The Signal that holds the scoped Theme.</param>
internal sealed class ThemeScope(Func<Theme, Theme> scope, Signal<Theme> scoped)
{
    /// <summary>Gets the Signal that holds the scoped Theme.</summary>
    public Signal<Theme> Scoped => scoped;

    /// <summary>Makes the scoped Theme from a new enclosing Theme.</summary>
    /// <param name="enclosing">The enclosing Theme.</param>
    public void Replace(Theme enclosing) => scoped.Value = scope(enclosing);
}
