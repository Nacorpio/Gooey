namespace Gooey.Components;

/// <summary>The row a Checkbox or a Switch is made of: a control and a label beside it, which both take the pointer, as high as a hit target at least.</summary>
internal static class ToggleRow
{
    /// <summary>The color of an Element that is only there to take the pointer.</summary>
    private static readonly Color _invisible = new(0f, 0f, 0f, 0f);

    /// <summary>Adds the row, which the Behaviors go on.</summary>
    /// <param name="setup">Adds the Elements of the Component.</param>
    /// <returns>The row.</returns>
    public static Box AddRoot(ComponentSetup setup)
    {
        var root = setup.AddBox(default, _invisible);
        var metrics = new Metrics(root, setup.Watch(GooeyTokens.Space2), setup.Watch(GooeyTokens.SizeHitTargetMinimum));
        metrics.Follow();

        return root;
    }

    /// <summary>Adds the focus ring, a Box around the control that is larger by the ring width.</summary>
    /// <param name="setup">Adds the Elements of the Component.</param>
    /// <param name="root">The row.</param>
    /// <returns>The ring.</returns>
    public static Box AddRing(ComponentSetup setup, Box root)
    {
        var ring = root.AddBox(default, Color.Black);
        ring.Layout = new FlexLayout { Padding = new LayoutInsets(setup.Read(GooeyTokens.SizeFocusRingWidth)), Alignment = LayoutAlignment.Center };

        return ring;
    }

    /// <summary>Adds the label after the control, when there is one.</summary>
    /// <param name="setup">Adds the Elements of the Component.</param>
    /// <param name="root">The row.</param>
    /// <param name="label">The text, which may be empty.</param>
    /// <param name="part">The Part Style of the label.</param>
    /// <returns>The Styler of the label, or <see langword="null"/> when there is no label.</returns>
    public static PartStyler? AddLabel(ComponentSetup setup, Box root, string label, PartStyle part)
    {
        if (label.Length == 0)
            return null;

        var text = root.AddText(default, label, setup.Read(GooeyTokens.FontBody), Color.Black);

        return setup.Style(text, part);
    }

    /// <summary>Sets the initial states of the Stylers of a gallery, and disables the row when the props say so.</summary>
    /// <param name="root">The row.</param>
    /// <param name="ring">The Styler of the focus ring.</param>
    /// <param name="stylers">The Stylers of the other Parts.</param>
    /// <param name="initial">The states the Component starts in.</param>
    /// <param name="isDisabled">Whether the props disable the Component.</param>
    public static void Start(Box root, PartStyler ring, IReadOnlyList<PartStyler> stylers, InteractionState initial, bool isDisabled)
    {
        var states = initial & ~InteractionState.Disabled;
        ring.State |= states & (InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow);
        foreach (var styler in stylers)
            styler.State |= states;

        if (isDisabled || (initial & InteractionState.Disabled) != 0)
            ((Element)root).IsEnabled = false;
    }

    /// <summary>Lays the row out from the Tokens, again when the Density or the Theme changes them.</summary>
    private sealed class Metrics
    {
        /// <summary>The row.</summary>
        private readonly Box _root;

        /// <summary>The room between the control and the label.</summary>
        private readonly Signal<float> _gap;

        /// <summary>The least height of anything that takes input.</summary>
        private readonly Signal<float> _minimum;

        /// <summary>Creates the layout of a row.</summary>
        /// <param name="root">The row.</param>
        /// <param name="gap">The room between the control and the label.</param>
        /// <param name="minimum">The least height of anything that takes input.</param>
        public Metrics(Box root, Signal<float> gap, Signal<float> minimum)
        {
            _root = root;
            _gap = gap;
            _minimum = minimum;
        }

        /// <summary>Applies the layout now, and whenever one of the Tokens changes, until the row is removed.</summary>
        public void Follow()
        {
            ((Element)_root).Bind(_gap, this, static (metrics, _) => metrics.Apply());
            ((Element)_root).Bind(_minimum, this, static (metrics, _) => metrics.Apply());
        }

        /// <summary>Writes the layout and the minimum height of the row.</summary>
        private void Apply()
        {
            _root.Layout = new FlexLayout { ColumnGap = _gap.Value, Alignment = LayoutAlignment.Center };
            ((Element)_root).SetLayoutValue(FlexLayout.MinHeight, _minimum.Value);
            _root.Bounds = new Rect(0f, 0f, 0f, _minimum.Value);
        }
    }
}
