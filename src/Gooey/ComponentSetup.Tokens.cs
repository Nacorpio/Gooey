namespace Gooey;

public sealed partial class ComponentSetup
{
    /// <summary>Reads the value of a Token where the Component is mounted.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <returns>The value of the Token in the nearest Theme, its Variant and the nearest Density, or its default when the Environment holds no Theme.</returns>
    /// <remarks>
    /// <para>
    /// The Theme is the nearest one in the <see cref="Environment"/>, and the Variant is the nearest one too, or light
    /// when there is none. The value is the one at this moment: use <see cref="Watch{T}"/> to follow it. Reading
    /// allocates nothing and can happen at any time, also after the Component has run.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The Theme was made for another registry than the one that declared <paramref name="token"/>.</exception>
    public T Read<T>(Token<T> token)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        return ThemeWatch<T>.Current(token, Find<Signal<Theme>>(), Find<Signal<ThemeVariant>>(), Find<Signal<Density>>());
    }

    /// <summary>Follows the value of a Token where the Component is mounted.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <returns>A Signal that holds the value of the Token, and is written when the Theme or the Variant changes it. It is not written when they change something else, so an Element bound to it is redrawn only when its value changes.</returns>
    /// <remarks>
    /// <para>
    /// Call it while the Component runs, so the Component owns the subscription and ends it when it is unmounted. Bind
    /// the Signal to an Element property, such as <c>box.BindFill(setup.Watch(accent))</c>.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The Theme was made for another registry than the one that declared <paramref name="token"/>.</exception>
    public Signal<T> Watch<T>(Token<T> token)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        var watch = new ThemeWatch<T>(token, Find<Signal<Theme>>(), Find<Signal<ThemeVariant>>(), Find<Signal<Density>>());
        watch.Follow();

        return watch.Value;
    }

    /// <summary>Provides a Theme that never changes to the Component's subtree.</summary>
    /// <param name="theme">The Theme. It hides the enclosing Theme for this subtree only.</param>
    /// <remarks>
    /// <para>
    /// Like every provided value, it is provided before the Component adds its Element. Sibling subtrees are not
    /// affected.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="theme"/> is <see langword="null"/>.</exception>
    public void ProvideTheme(Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);

        Provide(new Signal<Theme>(theme));
    }

    /// <summary>Provides a Theme made from the enclosing Theme to the Component's subtree, such as one that overrides a few Tokens.</summary>
    /// <param name="scope">The function that makes the Theme from the enclosing one. It runs now and again each time the enclosing Theme is replaced, never per frame. Make it <see langword="static"/> when it captures nothing.</param>
    /// <remarks>
    /// <para>
    /// Where the scoped Theme inherits, it follows the enclosing one when that is replaced; where it overrides a Token,
    /// it keeps its own value.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// setup.ProvideTheme(static theme => theme.Derive().With(HudTokens.Accent, Color.White));
    /// </code>
    /// </example>
    /// <exception cref="ArgumentNullException"><paramref name="scope"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Environment holds no Theme, so there is nothing to make the scoped Theme from. Provide one with <see cref="ThemeEnvironment.WithTheme(EnvironmentValues, Theme)"/>.</exception>
    public void ProvideTheme(Func<Theme, Theme> scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var enclosing = Find<Signal<Theme>>()
            ?? throw new InvalidOperationException("The Environment holds no Theme to make a scoped Theme from. Provide one with WithTheme when the window is created.");
        var link = new ThemeScope(scope, new Signal<Theme>(scope(enclosing.Value)));
        enclosing.Subscribe(link, static (link, theme) => link.Replace(theme));

        Provide(link.Scoped);
    }

    /// <summary>Provides a Theme Variant that never changes to the Component's subtree, whatever Variant the app uses.</summary>
    /// <param name="variant">The Variant. It hides the enclosing Variant for this subtree only.</param>
    public void ProvideThemeVariant(ThemeVariant variant) => Provide(new Signal<ThemeVariant>(variant));

    /// <summary>Provides a Density that never changes to the Component's subtree, whatever Density the app uses.</summary>
    /// <param name="density">The Density. It hides the enclosing Density for this subtree only.</param>
    public void ProvideDensity(Density density) => Provide(new Signal<Density>(density));

    /// <summary>Finds the nearest value of a type in the Environment.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <returns>The value, or <see langword="null"/> when there is none.</returns>
    private T? Find<T>()
        where T : class => Environment.TryGet<T>(out var value) ? value : null;

    /// <summary>Styles a Box with the Part Style of a Part, and keeps it styled as its state, the Theme and the Variant change.</summary>
    /// <param name="box">The Box.</param>
    /// <param name="part">The Part Style. Its idle Style is applied now.</param>
    /// <returns>The Styler, whose <see cref="PartStyler.State"/> a Behavior sets.</returns>
    /// <remarks>
    /// <para>
    /// Call it while the Component runs, so the Component owns the subscription and ends it when it is unmounted.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="part"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The Part Style uses a Token of another registry than the Theme's.</exception>
    public PartStyler Style(Box box, PartStyle part) => MakeStyler(part, box, null, StyleVariant.Default);

    /// <inheritdoc cref="Style(Box, PartStyle)"/>
    /// <param name="box">The Box.</param>
    /// <param name="part">The Part Style. Its idle Style in the Variant is applied now.</param>
    /// <param name="variant">The Style Variant of the Part. One the Part does not declare is reported, and gives the default look.</param>
    public PartStyler Style(Box box, PartStyle part, StyleVariant variant) => MakeStyler(part, box, null, variant);

    /// <summary>Styles a Text with the Part Style of a Part, and keeps it styled as its state, the Theme and the Variant change.</summary>
    /// <param name="text">The Text. Only the text color and the font of the Part Style apply.</param>
    /// <param name="part">The Part Style. Its idle Style is applied now.</param>
    /// <returns>The Styler, whose <see cref="PartStyler.State"/> a Behavior sets.</returns>
    /// <remarks>
    /// <para>
    /// Call it while the Component runs, so the Component owns the subscription and ends it when it is unmounted.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="part"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The Part Style uses a Token of another registry than the Theme's.</exception>
    public PartStyler Style(Text text, PartStyle part) => MakeStyler(part, null, text, StyleVariant.Default);

    /// <inheritdoc cref="Style(Text, PartStyle)"/>
    /// <param name="text">The Text. Only the text color and the font of the Part Style apply.</param>
    /// <param name="part">The Part Style. Its idle Style in the Variant is applied now.</param>
    /// <param name="variant">The Style Variant of the Part. One the Part does not declare is reported, and gives the default look.</param>
    public PartStyler Style(Text text, PartStyle part, StyleVariant variant) => MakeStyler(part, null, text, variant);

    /// <summary>Makes a Styler and subscribes it.</summary>
    /// <param name="part">The Part Style.</param>
    /// <param name="box">The Box, or <see langword="null"/>.</param>
    /// <param name="text">The Text, or <see langword="null"/>.</param>
    /// <param name="variant">The Style Variant.</param>
    /// <returns>The Styler.</returns>
    private PartStyler MakeStyler(PartStyle part, Box? box, Text? text, StyleVariant variant)
    {
        ArgumentNullException.ThrowIfNull(part);

        var styler = new PartStyler(_window, part, box, text, Find<Signal<Theme>>(), Find<Signal<ThemeVariant>>(), variant);
        styler.Follow();

        return styler;
    }
}
