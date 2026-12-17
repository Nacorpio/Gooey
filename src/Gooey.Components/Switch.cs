using Gooey.Input;

namespace Gooey.Components;

/// <summary>The Switch Component: a track and a thumb that are on or off, with a label that toggles it too.</summary>
/// <remarks>
/// <para>
/// A Switch is assembled from the public Behaviors <see cref="Hoverable"/>, <see cref="Pressable"/>,
/// <see cref="Toggleable"/> and <see cref="Focusable"/>, and styled by the Part Styles of <see cref="SwitchParts"/>. The
/// Behaviors sit on the row, so the track and the label both take the pointer. A click and Space toggle it, and Enter does
/// not.
/// </para>
/// <para>
/// The thumb sits at the start of the track while the Switch is off and at the end while it is on, by the justification of
/// the track's layout, so a mirrored flow direction mirrors it without code. The value is a <see cref="Signal{T}"/>. It
/// declares the role <see cref="AutomationRole.Switch"/> and the state <see cref="AutomationStates.Checked"/> as data. The
/// row is as high as <c>size.hit-target-minimum</c> at every Density.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var dark = new Signal&lt;bool&gt;(false);
/// var toggle = window.Mount(Switch.Create, new SwitchProps("Dark mode", dark) { OnToggleAction = isDark =&gt; ApplyTheme(isDark) });
/// toggle.Position = new Point(16f, 16f);
/// </code>
/// </example>
public static class Switch
{
    /// <summary>The room between the thumb and the edge of the track, in logical pixels.</summary>
    private const float ThumbInset = 2f;

    /// <summary>Adds the Elements of a Switch and the Behaviors that make it work.</summary>
    /// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
    /// <param name="props">The values the caller gives the Switch.</param>
    /// <returns>The outermost Element, the row, which has no width of its own: it is as wide as the track, the ring and the label.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/> or <paramref name="props"/> is <see langword="null"/>.</exception>
    public static Element Create(ComponentSetup setup, SwitchProps props)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(props);

        var width = setup.Read(GooeyTokens.SizeSwitchWidth);
        var height = setup.Read(GooeyTokens.SizeSwitchHeight);
        var borderWidth = setup.Read(GooeyTokens.SizeBorderWidth);
        var thumbSize = height - (2f * (borderWidth + ThumbInset));

        var root = ToggleRow.AddRoot(setup);
        var ring = ToggleRow.AddRing(setup, root);
        var border = ring.AddBox(new Rect(0f, 0f, width, height), Color.Black);
        border.Layout = new FlexLayout { Padding = new LayoutInsets(borderWidth), Alignment = LayoutAlignment.Center };
        var track = border.AddBox(new Rect(0f, 0f, width - (2f * borderWidth), height - (2f * borderWidth)), Color.Black);
        var thumb = track.AddBox(new Rect(0f, 0f, thumbSize, thumbSize), Color.Black);

        var ringStyler = setup.Style(ring, SwitchParts.FocusRing);
        var borderStyler = setup.Style(border, SwitchParts.Border);
        var trackStyler = setup.Style(track, SwitchParts.Track);
        var thumbStyler = setup.Style(thumb, SwitchParts.Thumb);
        var labelStyler = ToggleRow.AddLabel(setup, root, props.Label, SwitchParts.Label);

        var variantStylers = new[] { borderStyler, trackStyler, thumbStyler };
        var stylers = labelStyler is null ? variantStylers : [.. variantStylers, labelStyler];

        var slide = new Slide(track);
        slide.Show(props.IsChecked.Value);
        ((Element)ring).Bind(props.IsChecked, slide, static (target, isChecked) => target.Show(isChecked));

        root.AddHoverable(stylers);
        var pressable = root.AddPressable(stylers);
        pressable.Role = AutomationRole.Switch;
        pressable.Name = props.Name ?? props.Label;
        pressable.InvokesOnEnter = false;
        var toggleable = new Toggleable(pressable, props.IsChecked, null, variantStylers);
        root.AddBehavior(toggleable);
        root.AddBehavior(new Focusable([ringStyler, .. stylers]));
        ToggleWiring.Connect(setup, toggleable, props.OnToggle, props.OnToggleAction);

        ToggleRow.Start(root, ringStyler, stylers, props.InitialState, props.IsDisabled);

        return root;
    }

    /// <summary>Moves the thumb to the start or the end of the track.</summary>
    private sealed class Slide
    {
        /// <summary>The layout that puts the thumb at the start of the track, made once so that toggling allocates nothing.</summary>
        private static readonly FlexLayout _start = new() { Padding = new LayoutInsets(ThumbInset), Alignment = LayoutAlignment.Center, Justification = LayoutDistribution.Start };

        /// <summary>The layout that puts the thumb at the end of the track, made once so that toggling allocates nothing.</summary>
        private static readonly FlexLayout _end = new() { Padding = new LayoutInsets(ThumbInset), Alignment = LayoutAlignment.Center, Justification = LayoutDistribution.End };

        /// <summary>The track, whose layout places the thumb.</summary>
        private readonly Box _track;

        /// <summary>Creates the thumb's movement along a track.</summary>
        /// <param name="track">The track.</param>
        public Slide(Box track) => _track = track;

        /// <summary>Places the thumb at the end of the track while the Switch is on, and at the start otherwise.</summary>
        /// <param name="isChecked">Whether the Switch is on.</param>
        public void Show(bool isChecked) => _track.Layout = isChecked ? _end : _start;
    }
}
