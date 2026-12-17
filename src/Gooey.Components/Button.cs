using Gooey.Commands;
using Gooey.Input;

namespace Gooey.Components;

/// <summary>The Button Component: a labeled face, with an optional icon, that runs a Command when it is invoked.</summary>
/// <remarks>
/// <para>
/// A Button is assembled from the public Behaviors <see cref="Hoverable"/>, <see cref="Pressable"/> and
/// <see cref="Focusable"/>, and styled by the Part Styles of <see cref="ButtonParts"/>, so an app can attach the same
/// Behaviors to any Element and a Theme restyles it with Tokens. Its Parts are the focus ring (the Element it returns),
/// the face inside it, the icon Slot and the label. The Behaviors sit on the outermost Element, so the whole of the
/// Button takes the pointer.
/// </para>
/// <para>
/// The pointer, Enter and Space invoke it and give the same result: <see cref="ButtonProps.OnInvoke"/> runs through the
/// Command registry of the window, then <see cref="ButtonProps.OnInvokeAction"/>. Hover, press, focus and disabled states
/// are set through the Stylers of the Parts, so a state change writes the fill and text color of two Elements and redraws
/// only those, and allocates nothing. The focus ring shows after keyboard navigation and not after a click.
/// </para>
/// <para>
/// The face is as high as <c>size.control-height</c>, never below <c>size.hit-target-minimum</c>, and is padded by
/// <c>space.3</c>. Both follow the Density of the Environment, also after the Button is mounted. A mirrored flow
/// direction mirrors the Button, icon first. Its Transitions are declared in <see cref="ButtonParts.Transitions"/>, and
/// its role, name and state in <see cref="ButtonProps.Automation"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var save = window.Mount(Button.Create, new ButtonProps("Save")
/// {
///     Variant = ButtonVariants.Primary,
///     OnInvoke = CommandInvocation.Of&lt;SaveDocument&gt;(),
/// });
/// save.Position = new Point(16f, 16f);
/// </code>
/// </example>
public static class Button
{
    /// <summary>Adds the Elements of a Button and the Behaviors that make it work.</summary>
    /// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
    /// <param name="props">The values the caller gives the Button.</param>
    /// <returns>The outermost Element, the focus ring, which has no size of its own: it is as large as the face, the ring and the room for both.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/> or <paramref name="props"/> is <see langword="null"/>.</exception>
    public static Element Create(ComponentSetup setup, ButtonProps props)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(props);

        return Build(setup, props).Ring;
    }

    /// <summary>Adds the Elements of a Button, and gives the Behavior and the Stylers a Component built on the Button needs.</summary>
    /// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
    /// <param name="props">The values the caller gives the Button.</param>
    /// <returns>The parts of the Button.</returns>
    internal static Built Build(ComponentSetup setup, ButtonProps props)
    {
        var ringWidth = setup.Read(GooeyTokens.SizeFocusRingWidth);
        var iconSize = setup.Read(GooeyTokens.SizeIcon);

        var ring = setup.AddBox(default, Color.Black);
        ring.Layout = new FlexLayout { Padding = new LayoutInsets(ringWidth), Alignment = LayoutAlignment.Center };

        var face = ring.AddBox(default, Color.Black);
        Element faceElement = face;

        var ringStyler = setup.Style(ring, ButtonParts.FocusRing);
        var faceStyler = setup.Style(face, ButtonParts.Root, props.Variant);
        var stateful = new List<PartStyler>(3) { faceStyler };

        if (props.Icon is not null || props.IconName is not null)
        {
            var slot = faceElement.AddGroup();
            slot.Layout = new FlexLayout { Alignment = LayoutAlignment.Center, Justification = LayoutDistribution.Center };
            slot.SetLayoutValue(FlexLayout.MinWidth, iconSize);
            slot.SetLayoutValue(FlexLayout.MinHeight, iconSize);
            props.Icon?.Invoke(slot);
            if (props.IconName is { } iconName)
                stateful.Add(Icon.AddGlyph(setup, slot, iconName, iconSize, ButtonParts.Glyph, props.Variant));
        }

        var hasLabel = props.Label.Length > 0;
        if (hasLabel)
        {
            var label = face.AddText(default, props.Label, setup.Read(GooeyTokens.FontBody), Color.Black);
            stateful.Add(setup.Style(label, ButtonParts.Label, props.Variant));
        }

        var metrics = new Metrics(face, hasLabel, setup.Watch(GooeyTokens.SizeControlHeight), setup.Watch(GooeyTokens.SizeHitTargetMinimum), setup.Watch(GooeyTokens.Space3), setup.Watch(GooeyTokens.Space1));
        metrics.Follow(ring);

        var stylers = stateful.ToArray();
        ring.AddHoverable(stylers);
        var pressable = ring.AddPressable(stylers);
        ring.AddBehavior(new Focusable([ringStyler, .. stylers]));

        pressable.Role = AutomationRole.Button;
        pressable.Name = props.Name ?? props.Label;
        if (props.OnInvoke is not null || props.OnInvokeAction is not null)
        {
            var registry = props.OnInvoke is null ? null : setup.Environment.Get<CommandRegistry>();
            pressable.Invoked += () =>
            {
                if (props.OnInvoke is { } command)
                    command.Invoke(registry!);

                props.OnInvokeAction?.Invoke();
            };
        }

        var initial = props.InitialState & ~InteractionState.Disabled;
        ringStyler.State |= initial & (InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow);
        foreach (var styler in stylers)
            styler.State |= initial;
        if (props.IsDisabled || (props.InitialState & InteractionState.Disabled) != 0)
            ((Element)ring).IsEnabled = false;

        return new Built(ring, pressable, stylers);
    }

    /// <summary>What a Button is made of, for a Component built on it, such as a Toggle Button.</summary>
    /// <param name="Ring">The outermost Element, the focus ring.</param>
    /// <param name="Pressable">The Behavior that invokes the Button.</param>
    /// <param name="Stylers">The Stylers of the face, the glyph and the label, in that order, without the ones the Button has none of.</param>
    internal sealed record Built(Box Ring, Pressable Pressable, PartStyler[] Stylers);

    /// <summary>Sizes the face and its content from the Tokens, again when the Density or the Theme changes them.</summary>
    private sealed class Metrics
    {
        /// <summary>The face.</summary>
        private readonly Box _face;

        /// <summary>Whether the Button has a label; without one the face is a square that holds an icon.</summary>
        private readonly bool _hasLabel;

        /// <summary>The height of a control.</summary>
        private readonly Signal<float> _height;

        /// <summary>The least height and width of anything that takes input.</summary>
        private readonly Signal<float> _minimum;

        /// <summary>The room between the edge of the face and its content.</summary>
        private readonly Signal<float> _padding;

        /// <summary>The room between the icon and the label.</summary>
        private readonly Signal<float> _gap;

        /// <summary>Creates the sizing of a face, and applies it.</summary>
        /// <param name="face">The face.</param>
        /// <param name="hasLabel">Whether the Button has a label.</param>
        /// <param name="height">The height of a control.</param>
        /// <param name="minimum">The least height and width of anything that takes input.</param>
        /// <param name="padding">The room between the edge of the face and its content.</param>
        /// <param name="gap">The room between the icon and the label.</param>
        public Metrics(Box face, bool hasLabel, Signal<float> height, Signal<float> minimum, Signal<float> padding, Signal<float> gap)
        {
            _face = face;
            _hasLabel = hasLabel;
            _height = height;
            _minimum = minimum;
            _padding = padding;
            _gap = gap;
        }

        /// <summary>Applies the sizing now, and whenever one of the Tokens changes, until the owner is removed.</summary>
        /// <param name="owner">The Element whose removal ends the following.</param>
        public void Follow(Element owner)
        {
            owner.Bind(_height, this, static (metrics, _) => metrics.Apply());
            owner.Bind(_minimum, this, static (metrics, _) => metrics.Apply());
            owner.Bind(_padding, this, static (metrics, _) => metrics.Apply());
            owner.Bind(_gap, this, static (metrics, _) => metrics.Apply());
        }

        /// <summary>Writes the size, the minimum width and the layout of the face.</summary>
        private void Apply()
        {
            var minimum = _minimum.Value;
            var height = Math.Max(_height.Value, minimum);
            _face.Bounds = new Rect(0f, 0f, 0f, height);
            ((Element)_face).SetLayoutValue(FlexLayout.MinWidth, _hasLabel ? minimum : height);
            _face.Layout = new FlexLayout
            {
                ColumnGap = _gap.Value,
                Padding = _hasLabel ? new LayoutInsets(_padding.Value, 0f, _padding.Value, 0f) : default,
                Alignment = LayoutAlignment.Center,
                Justification = LayoutDistribution.Center,
            };
        }
    }
}
