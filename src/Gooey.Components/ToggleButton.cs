namespace Gooey.Components;

/// <summary>The Toggle Button Component: a <see cref="Button"/> that stays pressed in, for an option such as bold or a filter.</summary>
/// <remarks>
/// <para>
/// A Toggle Button is a Button with a <see cref="Toggleable"/> on it. It has the Parts, Behaviors, states and Density of
/// a Button, and its Style Variant follows the value: the Variant of <see cref="ToggleButtonProps.Variant"/> while it is off,
/// and <see cref="ButtonVariants.Primary"/> while it is on. Pointer, Space and Enter toggle it, and each runs the same
/// handler once.
/// </para>
/// <para>
/// It declares the role <see cref="AutomationRole.ToggleButton"/> and the state <see cref="AutomationStates.Checked"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var italic = new Signal&lt;bool&gt;(false);
/// var button = window.Mount(ToggleButton.Create, new ToggleButtonProps("Italic", italic) { OnToggle = CommandInvocation.Of&lt;ToggleItalic&gt;() });
/// button.Position = new Point(16f, 16f);
/// </code>
/// </example>
public static class ToggleButton
{
    /// <summary>Adds the Elements of a Toggle Button and the Behaviors that make it work.</summary>
    /// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
    /// <param name="props">The values the caller gives the Toggle Button.</param>
    /// <returns>The outermost Element, the focus ring, which has no size of its own: it is as large as the face, the ring and the room for both.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/> or <paramref name="props"/> is <see langword="null"/>.</exception>
    public static Element Create(ComponentSetup setup, ToggleButtonProps props)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(props);

        var built = Button.Build(setup, new ButtonProps(props.Label)
        {
            IconName = props.IconName,
            Variant = props.Variant,
            IsDisabled = props.IsDisabled,
            Name = props.Name,
            InitialState = props.InitialState,
        });

        built.Pressable.Role = AutomationRole.ToggleButton;
        var toggleable = new Toggleable(built.Pressable, props.IsChecked, null, built.Stylers)
        {
            UncheckedVariant = props.Variant,
            CheckedVariant = ButtonVariants.Primary,
            MixedVariant = ButtonVariants.Primary,
        };
        built.Ring.AddBehavior(toggleable);
        ToggleWiring.Connect(setup, toggleable, props.OnToggle, props.OnToggleAction);

        return built.Ring;
    }
}
