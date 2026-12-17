using Gooey.Input;

namespace Gooey.Components;

/// <summary>The Checkbox Component: a box that is checked or not, or mixed, with a label that toggles it too.</summary>
/// <remarks>
/// <para>
/// A Checkbox is assembled from the public Behaviors <see cref="Hoverable"/>, <see cref="Pressable"/>,
/// <see cref="Toggleable"/> and <see cref="Focusable"/>, and styled by the Part Styles of <see cref="CheckboxParts"/>.
/// The Behaviors sit on the row, so the box and the label both take the pointer. A click and Space toggle it, and Enter
/// does not. The check mark is a glyph of the icon font, so it is crisp at every size.
/// </para>
/// <para>
/// The value is a <see cref="Signal{T}"/>. With <see cref="CheckboxProps.IsMixed"/> the Checkbox can also be mixed, which
/// shows a dash and which toggling turns into checked. It declares the role <see cref="AutomationRole.Checkbox"/> and
/// the states <see cref="AutomationStates.Checked"/> and <see cref="AutomationStates.Mixed"/> as data. The row is
/// as high as <c>size.hit-target-minimum</c> at every Density, and a mirrored flow direction mirrors it, box first.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var all = new Signal&lt;bool&gt;(false);
/// var some = new Signal&lt;bool&gt;(true);
/// var checkbox = window.Mount(Checkbox.Create, new CheckboxProps("Select all", all) { IsMixed = some });
/// checkbox.Position = new Point(16f, 16f);
/// </code>
/// </example>
public static class Checkbox
{
    /// <summary>Adds the Elements of a Checkbox and the Behaviors that make it work.</summary>
    /// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
    /// <param name="props">The values the caller gives the Checkbox.</param>
    /// <returns>The outermost Element, the row, which has no width of its own: it is as wide as the box, the ring and the label.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="setup"/> or <paramref name="props"/> is <see langword="null"/>.</exception>
    public static Element Create(ComponentSetup setup, CheckboxProps props)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(props);

        var boxSize = setup.Read(GooeyTokens.SizeCheckbox);
        var borderWidth = setup.Read(GooeyTokens.SizeBorderWidth);
        var checkGlyph = Icon.GetGlyph(setup, "check");
        var mixedGlyph = Icon.GetGlyph(setup, "minus");

        var root = ToggleRow.AddRoot(setup);
        var ring = ToggleRow.AddRing(setup, root);
        var border = ring.AddBox(new Rect(0f, 0f, boxSize, boxSize), Color.Black);
        border.Layout = new FlexLayout { Padding = new LayoutInsets(borderWidth), Alignment = LayoutAlignment.Center };
        var face = border.AddBox(new Rect(0f, 0f, boxSize - (2f * borderWidth), boxSize - (2f * borderWidth)), Color.Black);
        face.Layout = new FlexLayout { Alignment = LayoutAlignment.Center, Justification = LayoutDistribution.Center };

        var ringStyler = setup.Style(ring, CheckboxParts.FocusRing);
        var borderStyler = setup.Style(border, CheckboxParts.Border);
        var faceStyler = setup.Style(face, CheckboxParts.Face);
        var glyphStyler = Icon.AddGlyph(setup, face, "check", boxSize * 0.75f, CheckboxParts.Glyph, StyleVariant.Default, out var glyph);
        var labelStyler = ToggleRow.AddLabel(setup, root, props.Label, CheckboxParts.Label);

        var variantStylers = new[] { borderStyler, faceStyler, glyphStyler };
        var stylers = labelStyler is null ? variantStylers : [.. variantStylers, labelStyler];

        if (props.IsMixed is { } mixed)
        {
            glyph.Content = mixed.Value ? mixedGlyph : checkGlyph;
            ((Element)ring).Bind(mixed, new MixedGlyph(glyph, checkGlyph, mixedGlyph), static (target, isMixed) => target.Show(isMixed));
        }

        root.AddHoverable(stylers);
        var pressable = root.AddPressable(stylers);
        pressable.Role = AutomationRole.Checkbox;
        pressable.Name = props.Name ?? props.Label;
        pressable.InvokesOnEnter = false;
        var toggleable = new Toggleable(pressable, props.IsChecked, props.IsMixed, variantStylers);
        root.AddBehavior(toggleable);
        root.AddBehavior(new Focusable([ringStyler, .. stylers]));
        ToggleWiring.Connect(setup, toggleable, props.OnToggle, props.OnToggleAction);

        ToggleRow.Start(root, ringStyler, stylers, props.InitialState, props.IsDisabled);

        return root;
    }

    /// <summary>Shows the check mark or the dash in the glyph, as the Checkbox is mixed or not.</summary>
    private sealed class MixedGlyph
    {
        /// <summary>The glyph.</summary>
        private Text _glyph;

        /// <summary>The text of the check mark.</summary>
        private readonly string _check;

        /// <summary>The text of the dash.</summary>
        private readonly string _dash;

        /// <summary>Creates the swap between the two icons.</summary>
        /// <param name="glyph">The glyph.</param>
        /// <param name="check">The text of the check mark.</param>
        /// <param name="dash">The text of the dash.</param>
        public MixedGlyph(Text glyph, string check, string dash)
        {
            _glyph = glyph;
            _check = check;
            _dash = dash;
        }

        /// <summary>Shows the dash while the Checkbox is mixed, and the check mark otherwise.</summary>
        /// <param name="isMixed">Whether the Checkbox is mixed.</param>
        public void Show(bool isMixed) => _glyph.Content = isMixed ? _dash : _check;
    }
}
