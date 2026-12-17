namespace Gooey.Components;

/// <summary>The Icon Button Component: a <see cref="Button"/> that holds only an icon, for an action that a picture says well enough.</summary>
/// <remarks>
/// <para>
/// An Icon Button is a Button with no label, so it has the same Parts, the same Style Variants (<see cref="ButtonVariants"/>,
/// Ghost by default), the same Behaviors and the same states, and an icon that follows every one of them. Its face is a
/// square as high as a Button, never below <c>size.hit-target-minimum</c>, at every Density.
/// </para>
/// <para>
/// It cannot be mounted without an accessible name, <see cref="IconButtonProps.Name"/>, because an icon alone tells a
/// screen reader and an Agent nothing. The Automation Tree reports the Button's role, that name and its state.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var close = window.Mount(IconButton.Create, new IconButtonProps("x", "Close") { OnInvokeAction = () =&gt; dialog.Close() });
/// close.Position = new Point(16f, 16f);
/// </code>
/// </example>
public static class IconButton
{
    /// <summary>Adds the Elements of an Icon Button and the Behaviors that make it work.</summary>
    /// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
    /// <param name="props">The values the caller gives the Icon Button.</param>
    /// <returns>The outermost Element, the focus ring, which has no size of its own: it is as large as the face, the ring and the room for both.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/> or <paramref name="props"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The accessible name is empty, or the icon set has no icon of the name.</exception>
    public static Element Create(ComponentSetup setup, IconButtonProps props)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(props);
        ArgumentException.ThrowIfNullOrWhiteSpace(props.Name);

        return Button.Create(setup, new ButtonProps(string.Empty)
        {
            IconName = props.IconName,
            Name = props.Name,
            Variant = props.Variant,
            OnInvoke = props.OnInvoke,
            OnInvokeAction = props.OnInvokeAction,
            IsDisabled = props.IsDisabled,
            InitialState = props.InitialState,
        });
    }
}
