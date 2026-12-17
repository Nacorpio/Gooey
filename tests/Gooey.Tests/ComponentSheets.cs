using Gooey;
using Gooey.Components;

/// <summary>The sheet of the Icon Button: a Ghost, Secondary, Primary and Danger row, each in every state.</summary>
public sealed class IconButtonSheet : ComponentSheet
{
    /// <summary>The Style Variants of the rows.</summary>
    private static readonly StyleVariant[] _variants = [ButtonVariants.Ghost, ButtonVariants.Secondary, ButtonVariants.Primary, ButtonVariants.Danger];

    /// <inheritdoc/>
    public override string Name => "icon-button";

    /// <inheritdoc/>
    public override IReadOnlyList<string> Rows { get; } = [.. _variants.Select(static variant => variant.Name)];

    /// <inheritdoc/>
    public override void AddCell(Element row, int rowIndex, string stateName, InteractionState state) =>
        row.Mount(IconButton.Create, new IconButtonProps("star", stateName) { Variant = _variants[rowIndex], InitialState = state });

    /// <inheritdoc/>
    public override IReadOnlyList<CellPart> Parts(int rowIndex) =>
    [
        new(ButtonParts.FocusRing, StyleVariant.Default, false, InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow | InteractionState.Disabled),
        new(ButtonParts.Root, _variants[rowIndex], false),
        new(ButtonParts.Glyph, _variants[rowIndex], true),
    ];
}

/// <summary>The sheet of the Toggle Button: off, on, and off in the Ghost look, each in every state.</summary>
public sealed class ToggleButtonSheet : ComponentSheet
{
    /// <summary>Gets the value and the Style Variant while off, of each row.</summary>
    private static readonly (bool IsOn, StyleVariant Off)[] _rows = [(false, ButtonVariants.Secondary), (true, ButtonVariants.Secondary), (false, ButtonVariants.Ghost)];

    /// <inheritdoc/>
    public override string Name => "toggle-button";

    /// <inheritdoc/>
    public override IReadOnlyList<string> Rows { get; } = ["off", "on", "off-ghost"];

    /// <inheritdoc/>
    public override void AddCell(Element row, int rowIndex, string stateName, InteractionState state) =>
        row.Mount(ToggleButton.Create, new ToggleButtonProps(stateName, new Signal<bool>(_rows[rowIndex].IsOn)) { Variant = _rows[rowIndex].Off, InitialState = state });

    /// <inheritdoc/>
    public override IReadOnlyList<CellPart> Parts(int rowIndex)
    {
        var variant = _rows[rowIndex].IsOn ? ButtonVariants.Primary : _rows[rowIndex].Off;

        return
        [
            new(ButtonParts.FocusRing, StyleVariant.Default, false, InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow | InteractionState.Disabled),
            new(ButtonParts.Root, variant, false),
            new(ButtonParts.Label, variant, true),
        ];
    }
}

/// <summary>The sheet of the Checkbox: unchecked, checked and mixed, each in every state.</summary>
public sealed class CheckboxSheet : ComponentSheet
{
    /// <summary>The Style Variants of the rows.</summary>
    private static readonly StyleVariant[] _variants = [StyleVariant.Default, ToggleVariants.Checked, ToggleVariants.Mixed];

    /// <inheritdoc/>
    public override string Name => "checkbox";

    /// <inheritdoc/>
    public override IReadOnlyList<string> Rows { get; } = ["unchecked", "checked", "mixed"];

    /// <inheritdoc/>
    public override int Width => 1100;

    /// <inheritdoc/>
    public override int Height => 150;

    /// <inheritdoc/>
    public override void AddCell(Element row, int rowIndex, string stateName, InteractionState state) =>
        row.Mount(Checkbox.Create, new CheckboxProps(stateName, new Signal<bool>(rowIndex == 1)) { IsMixed = new Signal<bool>(rowIndex == 2), InitialState = state });

    /// <inheritdoc/>
    public override IReadOnlyList<CellPart> Parts(int rowIndex) =>
    [
        new(null, StyleVariant.Default, false),
        new(CheckboxParts.FocusRing, StyleVariant.Default, false, InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow | InteractionState.Disabled),
        new(CheckboxParts.Border, _variants[rowIndex], false),
        new(CheckboxParts.Face, _variants[rowIndex], false),
        new(CheckboxParts.Glyph, _variants[rowIndex], true),
        new(CheckboxParts.Label, StyleVariant.Default, true),
    ];
}

/// <summary>The sheet of the Switch: off and on, each in every state.</summary>
public sealed class SwitchSheet : ComponentSheet
{
    /// <summary>The Style Variants of the rows.</summary>
    private static readonly StyleVariant[] _variants = [StyleVariant.Default, ToggleVariants.Checked];

    /// <inheritdoc/>
    public override string Name => "switch";

    /// <inheritdoc/>
    public override IReadOnlyList<string> Rows { get; } = ["off", "on"];

    /// <inheritdoc/>
    public override int Width => 1100;

    /// <inheritdoc/>
    public override int Height => 110;

    /// <inheritdoc/>
    public override void AddCell(Element row, int rowIndex, string stateName, InteractionState state) =>
        row.Mount(Switch.Create, new SwitchProps(stateName, new Signal<bool>(rowIndex == 1)) { InitialState = state });

    /// <inheritdoc/>
    public override IReadOnlyList<CellPart> Parts(int rowIndex) =>
    [
        new(null, StyleVariant.Default, false),
        new(SwitchParts.FocusRing, StyleVariant.Default, false, InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow | InteractionState.Disabled),
        new(SwitchParts.Border, _variants[rowIndex], false),
        new(SwitchParts.Track, _variants[rowIndex], false),
        new(SwitchParts.Thumb, _variants[rowIndex], false),
        new(SwitchParts.Label, StyleVariant.Default, true),
    ];
}
