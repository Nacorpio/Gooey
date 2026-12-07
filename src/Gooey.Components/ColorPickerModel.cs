namespace Gooey.Components;

/// <summary>The state and behavior of a Color Picker, without its drawing: the color it holds, its channels, its area and its Undo Stack steps.</summary>
/// <remarks>
/// <para>The model holds an <see cref="AuthoredColor"/> in <see cref="Current"/>. Moving a slider changes one channel of the case it holds, and switching the Color Space converts the color, so the color stays the same. A hue is not lost when the saturation or value passes through zero, because nothing round-trips through <see cref="Color"/> while the user edits.</para>
/// <para>The area is the plane of the two channels that are not the slider's: saturation and value for HSV. <see cref="AreaX"/> and <see cref="AreaY"/> are fractions of those channels' ranges, so a view maps them to pixels and back.</para>
/// <para>Each change is one step of the <see cref="UndoStack"/>. A drag is one step as well: between <see cref="BeginDrag"/> and <see cref="EndDrag"/> the color is written without recording anything, which keeps a drag at 0 bytes per frame, and the end records one step from where the drag started. Arrow-key steps that follow quickly coalesce.</para>
/// <para>A view binds to <see cref="Current"/> and writes through the model, so that every change can be undone. Writing the Signal directly changes the color without a step.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var undo = new UndoStack();
/// var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), undo);
///
/// picker.BeginDrag();
/// picker.SetArea(0.8f, 0.5f);          // on every pointer move
/// picker.EndDrag();                    // one undo step
///
/// picker.StepArea(1, 0, large: true);  // Shift+Right moves ten times further
/// picker.TrySetText("oklch(70% 0.1 200)");
///
/// undo.Undo();
/// </code>
/// </example>
public sealed class ColorPickerModel
{
    /// <summary>The share of a channel's range that one arrow-key step moves.</summary>
    private const float StepFraction = 0.01f;

    /// <summary>How many steps a Shift-arrow moves.</summary>
    private const int LargeStep = 10;

    /// <summary>The Undo Stack that changes are recorded on, or <see langword="null"/> for none.</summary>
    private readonly UndoStack? _undo;

    /// <summary>The coalesce key of arrow-key steps of the area, which belongs to this model alone.</summary>
    private readonly object _areaKey = new();

    /// <summary>Whether the picker is between <see cref="BeginDrag"/> and <see cref="EndDrag"/>.</summary>
    private bool _dragging;

    /// <summary>The color when the drag began.</summary>
    private AuthoredColor _dragStart;

    /// <summary>Whether the opacity is part of the color.</summary>
    private bool _alphaEnabled = true;

    /// <summary>Creates a Color Picker model that holds a color and that has not changed it yet.</summary>
    /// <param name="initial">The color to start from. It is also the old color of the preview.</param>
    /// <param name="undo">The Undo Stack of the document, or <see langword="null"/> to record no steps.</param>
    /// <exception cref="ArgumentException"><paramref name="initial"/> has no value.</exception>
    public ColorPickerModel(AuthoredColor initial, UndoStack? undo = null)
    {
        if (!initial.HasValue)
            throw new ArgumentException("The color has no value.", nameof(initial));

        Original = initial;
        Current = new(initial);
        _undo = undo;
    }

    /// <summary>Gets the color the picker started with, which a preview shows as the old color.</summary>
    public AuthoredColor Original { get; }

    /// <summary>Gets the color the picker holds, which a preview shows as the new color. Its case is the picker's Color Space.</summary>
    public Signal<AuthoredColor> Current { get; }

    /// <summary>Gets the Color Space the picker edits in, which is the case of <see cref="Current"/>.</summary>
    public ColorSpace Space => Current.Value.Space!.Value;

    /// <summary>Gets or sets whether the opacity is part of the color. Turning it off makes the color opaque, without a step. The default is <see langword="true"/>.</summary>
    public bool AlphaEnabled
    {
        get => _alphaEnabled;
        set
        {
            _alphaEnabled = value;
            if (!value && Current.Value.GetChannel(ColorChannel.AlphaIndex) != 1f)
                Current.Value = Current.Value.WithChannel(ColorChannel.AlphaIndex, 1f);
        }
    }

    /// <summary>Gets the index of the channel that the slider next to the area edits: the hue where there is one.</summary>
    public int SliderChannel => Space switch
    {
        ColorSpace.OkLch => 2,
        _ => 0,
    };

    /// <summary>Gets the index of the channel along the horizontal axis of the area.</summary>
    public int AreaXChannel => 1;

    /// <summary>Gets the index of the channel along the vertical axis of the area.</summary>
    public int AreaYChannel => Space == ColorSpace.OkLch ? 0 : 2;

    /// <summary>Gets or sets the position of the area's thumb along the horizontal axis, as a fraction of the channel's range from <c>0</c> to <c>1</c>. Setting it records one step.</summary>
    public float AreaX
    {
        get => Fraction(AreaXChannel);
        set => SetArea(value, AreaY);
    }

    /// <summary>Gets or sets the position of the area's thumb along the vertical axis, as a fraction of the channel's range from <c>0</c> to <c>1</c>, where <c>1</c> is the top of the area. Setting it records one step.</summary>
    public float AreaY
    {
        get => Fraction(AreaYChannel);
        set => SetArea(AreaX, value);
    }

    /// <summary>Gets the color as a CSS string, which is the value the Value pattern carries.</summary>
    public string Text => CssColor.Format(Current.Value);

    /// <summary>Converts the color to another Color Space, which keeps the color the same. It is not an edit and records no step.</summary>
    /// <param name="space">The Color Space to edit in.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="space"/> is not a Color Space.</exception>
    public void SwitchSpace(ColorSpace space) => Current.Value = Current.Value.ConvertTo(space);

    /// <summary>Gets one channel of the color.</summary>
    /// <param name="channel">The channel, from <c>0</c> to <c>2</c> for the color and <see cref="ColorChannel.AlphaIndex"/> for the opacity.</param>
    /// <returns>The value, in the units of <see cref="Space"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="channel"/> is not from <c>0</c> to <c>3</c>.</exception>
    public float GetChannel(int channel) => Current.Value.GetChannel(channel);

    /// <summary>Describes a channel of the picker's Color Space, which gives a slider its name and range.</summary>
    /// <param name="channel">The channel, from <c>0</c> to <c>2</c> for the color and <see cref="ColorChannel.AlphaIndex"/> for the opacity.</param>
    /// <returns>The channel.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="channel"/> is not from <c>0</c> to <c>3</c>.</exception>
    public ColorChannel DescribeChannel(int channel) => ColorChannel.Of(Space, channel);

    /// <summary>Sets one channel of the color, which leaves the other channels as they are. Outside a drag it records one step.</summary>
    /// <param name="channel">The channel, from <c>0</c> to <c>2</c> for the color and <see cref="ColorChannel.AlphaIndex"/> for the opacity.</param>
    /// <param name="value">The value, in the units of <see cref="Space"/>. It is limited to the range of <see cref="DescribeChannel"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="channel"/> is not from <c>0</c> to <c>3</c>.</exception>
    public void SetChannel(int channel, float value)
    {
        if (channel == ColorChannel.AlphaIndex && !_alphaEnabled)
            return;

        var range = DescribeChannel(channel);

        Change(Current.Value.WithChannel(channel, Math.Clamp(value, range.Minimum, range.Maximum)), key: null);
    }

    /// <summary>Moves the area's thumb to a position, which changes the two channels of the area as one change.</summary>
    /// <param name="x">The position along the horizontal axis, from <c>0</c> to <c>1</c>. It is limited to that range.</param>
    /// <param name="y">The position along the vertical axis, from <c>0</c> to <c>1</c>, where <c>1</c> is the top. It is limited to that range.</param>
    public void SetArea(float x, float y) => Change(WithArea(Current.Value, x, y), key: null);

    /// <summary>Moves the area's thumb by arrow-key steps. Steps that follow quickly join one undo step.</summary>
    /// <param name="right">The steps to the right, which is negative to move left.</param>
    /// <param name="up">The steps up, which is negative to move down.</param>
    /// <param name="large">Whether Shift is held, which moves ten times further.</param>
    public void StepArea(int right, int up, bool large = false)
    {
        var step = StepFraction * (large ? LargeStep : 1);

        Change(WithArea(Current.Value, AreaX + (right * step), AreaY + (up * step)), _areaKey);
    }

    /// <summary>Starts a drag, which ends with <see cref="EndDrag"/>. Changes in between are written without steps and do not allocate.</summary>
    /// <exception cref="InvalidOperationException">A drag is already running.</exception>
    public void BeginDrag()
    {
        if (_dragging)
            throw new InvalidOperationException("A drag is already running.");

        _dragging = true;
        _dragStart = Current.Value;
    }

    /// <summary>Ends the drag and records the whole drag as one step, when the color changed.</summary>
    /// <exception cref="InvalidOperationException">No drag is running.</exception>
    public void EndDrag()
    {
        if (!_dragging)
            throw new InvalidOperationException("No drag is running.");

        _dragging = false;
        var end = Current.Value;
        if (_undo is null || end == _dragStart)
            return;

        Record(_dragStart, end, key: null);
    }

    /// <summary>Sets the color from text in CSS syntax, such as a pasted hex or <c>rgb()</c> value. The color is written in the picker's Color Space. It records one step.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the text is a color, and <see langword="false"/> when it is not and nothing changed.</returns>
    public bool TrySetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!CssColor.TryParse(text, out var parsed))
            return false;

        var next = parsed.ConvertTo(Space);
        if (!_alphaEnabled)
            next = next.WithChannel(ColorChannel.AlphaIndex, 1f);

        Change(next, key: null);

        return true;
    }

    /// <summary>Gets the thumb position along one channel of the area.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The fraction of the channel's range, limited to <c>0</c> to <c>1</c>.</returns>
    private float Fraction(int channel)
    {
        var range = DescribeChannel(channel);

        return Math.Clamp((GetChannel(channel) - range.Minimum) / range.Range, 0f, 1f);
    }

    /// <summary>Makes a color with the area's two channels at a position.</summary>
    /// <param name="color">The color.</param>
    /// <param name="x">The horizontal position, limited to <c>0</c> to <c>1</c>.</param>
    /// <param name="y">The vertical position, limited to <c>0</c> to <c>1</c>.</param>
    /// <returns>The color.</returns>
    private AuthoredColor WithArea(AuthoredColor color, float x, float y)
    {
        var horizontal = DescribeChannel(AreaXChannel);
        var vertical = DescribeChannel(AreaYChannel);

        return color
            .WithChannel(AreaXChannel, horizontal.Minimum + (Math.Clamp(x, 0f, 1f) * horizontal.Range))
            .WithChannel(AreaYChannel, vertical.Minimum + (Math.Clamp(y, 0f, 1f) * vertical.Range));
    }

    /// <summary>Writes a new color, and records a step unless a drag is running.</summary>
    /// <param name="next">The new color.</param>
    /// <param name="key">The coalesce key of the step, or <see langword="null"/> for none.</param>
    private void Change(AuthoredColor next, object? key)
    {
        var previous = Current.Value;
        if (next == previous)
            return;

        if (_dragging || _undo is null)
        {
            Current.Value = next;

            return;
        }

        Record(previous, next, key);
    }

    /// <summary>Records a step that sets the color to one value, and back to another on undo, and applies it.</summary>
    /// <param name="previous">The color before.</param>
    /// <param name="next">The color after.</param>
    /// <param name="key">The coalesce key of the step, or <see langword="null"/> for none.</param>
    private void Record(AuthoredColor previous, AuthoredColor next, object? key) =>
        _undo!.Apply(new(() => Restore(next), () => Restore(previous), "Change color", key));

    /// <summary>Sets the color to a value, written in the Color Space the picker is in now, so that undo does not switch the picker's mode, and opaque when the opacity is off.</summary>
    /// <param name="color">The color.</param>
    private void Restore(AuthoredColor color)
    {
        color = color.ConvertTo(Space);

        Current.Value = _alphaEnabled ? color : color.WithChannel(ColorChannel.AlphaIndex, 1f);
    }
}
