namespace Gooey;

/// <summary>Applies the Style of a Part to one Element, and changes it when the state, the Theme or the Variant changes.</summary>
/// <remarks>
/// <para>
/// It is made with <see cref="ComponentSetup.Style(Box, PartStyle)"/> or <see cref="ComponentSetup.Style(Text, PartStyle)"/>.
/// It holds a <see cref="PartStyleTable"/> that is shared with the other Elements of the Part, and setting the state
/// reads a Style from it and writes the properties that changed. It allocates nothing, and only the Element it styles
/// is redrawn.
/// </para>
/// <para>
/// Behaviors set <see cref="State"/> when the pointer enters, a key is pressed, focus moves or the window is
/// deactivated. Tests and apps can set it too.
/// </para>
/// </remarks>
public sealed class PartStyler
{
    /// <summary>The window of the styled Element.</summary>
    private readonly Window _window;

    /// <summary>The Part Style.</summary>
    private readonly PartStyle _part;

    /// <summary>The Box that is styled, if any.</summary>
    private readonly Box? _box;

    /// <summary>The Text that is styled, if any.</summary>
    private readonly Text? _text;

    /// <summary>The Signal that holds the Theme, or <see langword="null"/> when the Environment holds none.</summary>
    private readonly Signal<Theme>? _theme;

    /// <summary>The Signal that holds the Theme Variant, or <see langword="null"/> when the Environment holds none.</summary>
    private readonly Signal<ThemeVariant>? _themeVariant;

    /// <summary>The table of the Theme and Variant.</summary>
    private PartStyleTable _table;

    /// <summary>The states that are set.</summary>
    private InteractionState _state;

    /// <summary>The Style Variant of the Part.</summary>
    private StyleVariant _variant;

    /// <summary>Creates a Styler and applies the idle Style.</summary>
    /// <param name="window">The window of the Element.</param>
    /// <param name="part">The Part Style.</param>
    /// <param name="box">The Box to style, or <see langword="null"/>.</param>
    /// <param name="text">The Text to style, or <see langword="null"/>.</param>
    /// <param name="theme">The Signal that holds the Theme, or <see langword="null"/>.</param>
    /// <param name="themeVariant">The Signal that holds the Theme Variant, or <see langword="null"/>.</param>
    /// <param name="variant">The Style Variant of the Part.</param>
    internal PartStyler(Window window, PartStyle part, Box? box, Text? text, Signal<Theme>? theme, Signal<ThemeVariant>? themeVariant, StyleVariant variant)
    {
        _window = window;
        _part = part;
        _box = box;
        _text = text;
        _theme = theme;
        _themeVariant = themeVariant;
        _variant = variant;
        _table = Resolve();
        Apply();
    }

    /// <summary>Gets the Part Style.</summary>
    public PartStyle Part => _part;

    /// <summary>Gets or sets the states that are set. The default is <see cref="InteractionState.Idle"/>.</summary>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public InteractionState State
    {
        get => _state;
        set
        {
            if (value == _state)
                return;

            _state = value;
            InvalidationCauseLog.RecordElement(_window.Id, _box?.Id ?? _text?.Id ?? default, InvalidationReason.InteractionStateChanged);
            Apply();
        }
    }

    /// <summary>Gets or sets the Style Variant of the Part. The default is <see cref="StyleVariant.Default"/>, the Part's own look.</summary>
    /// <remarks>
    /// <para>
    /// Choosing a Variant takes the shared table of the Variant and writes the properties that changed. A Variant the
    /// Part does not declare is reported once with <see cref="StyleDiagnostics"/>, and gives the default look.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public StyleVariant Variant
    {
        get => _variant;
        set
        {
            if (value == _variant)
                return;

            _variant = value;
            Restyle();
        }
    }

    /// <summary>Sets or clears one state and leaves the others as they are.</summary>
    /// <param name="state">The state or states to set or clear.</param>
    /// <param name="isSet"><see langword="true"/> to set them, <see langword="false"/> to clear them.</param>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Set(InteractionState state, bool isSet) => State = isSet ? _state | state : _state & ~state;

    /// <summary>Subscribes the Styler to its Theme and Variant, so it restyles the Element when they change.</summary>
    internal void Follow()
    {
        _theme?.Subscribe(this, static (styler, _) => styler.Restyle());
        _themeVariant?.Subscribe(this, static (styler, _) => styler.Restyle());
    }

    /// <summary>Gets the table of the current Theme and Variant.</summary>
    /// <returns>The table.</returns>
    private PartStyleTable Resolve() => _part.Resolve(_theme?.Value, _themeVariant?.Value ?? ThemeVariant.Light, _variant);

    /// <summary>Takes the table of a new Theme or Variant and applies the Style of the current state.</summary>
    private void Restyle()
    {
        _table = Resolve();
        Apply();
    }

    /// <summary>Writes the properties of the Style of the current state to the Element. A property that did not change redraws nothing.</summary>
    private void Apply()
    {
        var style = _table[_state];
        if (_box is { } box)
        {
            if (style.Fill is { } fill)
                box.Fill = fill;

            if (style.CornerRadius is { } radius)
                box.CornerRadius = radius;
        }

        if (_text is { } text)
        {
            if (style.TextColor is { } color)
                text.Color = color;

            if (style.Font is { } font)
                text.Font = font;
        }
    }
}
