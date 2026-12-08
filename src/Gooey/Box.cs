namespace Gooey;

/// <summary>A filled rectangle Element with rounded corners, added to a window with <see cref="Window.AddBox"/>.</summary>
/// <remarks>
/// <para>
/// A Box is a small handle to Element data that the window stores in contiguous arrays (ADR-0003). Copying it copies
/// the handle, not the Element, so every copy reads and changes the same Box.
/// </para>
/// <para>
/// A Box can hold child Elements. Once it is removed, with <see cref="Remove"/> or with an Element above it, every
/// member of its handles that reads or changes it throws <see cref="InvalidOperationException"/>.
/// </para>
/// <para>
/// Changing a property to a new value presents one frame; setting the value it already has presents none. A Box may
/// only be changed on its window's UI thread.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var box = window.AddBox(new Rect(8f, 8f, 120f, 40f), new Color(0.2f, 0.4f, 0.8f), cornerRadius: 10f);
/// box.Fill = new Color(0.8f, 0.2f, 0.2f);
/// </code>
/// </example>
public readonly partial struct Box : IEquatable<Box>
{
    /// <summary>The window that stores the Box.</summary>
    private readonly Window _window;

    /// <summary>The Element ID within the window.</summary>
    private readonly ElementId _id;

    /// <summary>Creates a handle to a Box stored by a window.</summary>
    /// <param name="window">The window that stores the Box.</param>
    /// <param name="id">The Element ID within the window.</param>
    internal Box(Window window, ElementId id)
    {
        _window = window;
        _id = id;
    }

    /// <summary>Gets or sets the rectangle the Box is given, in physical pixels from the top-left corner of the parent, or of the client area for a child of the window.</summary>
    /// <remarks>
    /// <para>A new position moves every Element below the Box with it; a new size moves none of them unless a layout places them.</para>
    /// <para>
    /// A width or height of <c>0</c> gives the Box no size of its own on that axis: it takes one from its layout, or from
    /// the layout of its parent. Under a parent with a layout the position is ignored. <see cref="LayoutBounds"/> says
    /// where the Box really is.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public Rect Bounds
    {
        get => _window.Elements.Given(_id);
        set => _window.SetGivenBounds(_id, value);
    }

    /// <summary>Gets or sets the fill color.</summary>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public Color Fill
    {
        get => _window.Elements.Fill(_id);
        set => _window.SetElement(_id, ref _window.Elements.Fill(_id), value);
    }

    /// <summary>Gets or sets the radius of every corner, in physical pixels, where <c>0</c> draws square corners.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a negative value or to not a number.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public float CornerRadius
    {
        get => _window.Elements.CornerRadius(_id);
        set
        {
            Window.VerifyCornerRadius(value, nameof(value));

            _window.SetElement(_id, ref _window.Elements.CornerRadius(_id), value);
        }
    }

    /// <summary>Adds a Box as the last child of the Box.</summary>
    /// <inheritdoc cref="Element.AddBox"/>
    public Box AddBox(Rect bounds, Color fill, float cornerRadius = 0f) => _window.AddBoxTo(_id, bounds, fill, cornerRadius);

    /// <summary>Adds a Text as the last child of the Box.</summary>
    /// <inheritdoc cref="Element.AddText(Point, string, Font, Color)"/>
    public Text AddText(Point origin, string content, Font font, Color color) => _window.AddTextTo(_id, origin, content, font, color);

    /// <summary>Gets or sets the font that the Texts below the Box take, unless they or an Element nearer to them set another. The default is <see langword="null"/>, which sets none.</summary>
    /// <remarks>
    /// <para>
    /// The font inherits as in CSS, and nothing else does: fills, corner radii and sizes belong to the Element that sets them. A
    /// Text added without a font takes this one, and a Text whose font was set or added keeps its own until
    /// <see cref="Text.ResetFont"/>. Setting it walks the Texts that read it, once, and allocates nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentException">The family of the font is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The size of the font is not a positive number.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public Font? TextFont
    {
        get => _window.Elements.TextFont(_id);
        set => _window.SetInheritedFont(_id, value);
    }

    /// <summary>Gets or sets the text color that the Texts below the Box take, unless they or an Element nearer to them set another. The default is <see langword="null"/>, which sets none; a Text with none above it is black.</summary>
    /// <remarks>
    /// <para>
    /// Inherits like <see cref="TextFont"/>. A Text whose color was set or added keeps its own until <see cref="Text.ResetColor"/>.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public Color? TextColor
    {
        get => _window.Elements.TextColor(_id);
        set => _window.SetInheritedColor(_id, value);
    }

    /// <summary>Adds a Text that takes its font and color from the Elements above it, as the last child of the Box.</summary>
    /// <param name="origin">The top-left corner of the Text, in physical pixels from the top-left corner of the parent of the Text.</param>
    /// <param name="content">The text.</param>
    /// <returns>A handle that reads and changes the new Text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">No Element above the new Text sets <see cref="TextFont"/>, the Box was removed, or the method is called from a thread other than the UI thread.</exception>
    public Text AddText(Point origin, string content) => _window.AddInheritingTextTo(_id, origin, content);

    /// <summary>Mounts a Component inside the Box.</summary>
    /// <inheritdoc cref="Element.Mount"/>
    public Element Mount<TProps>(Component<TProps> component, TProps props) => _window.MountIn(_id, component, props);

    /// <inheritdoc cref="Element.WindowPosition"/>
    /// <summary>Gets where the top-left corner of the Box is within the window, in physical pixels from the top-left corner of the client area.</summary>
    public Point WindowPosition => _window.GetWindowPosition(_id);

    /// <summary>Gets the ID of the Box within its window.</summary>
    public ElementId Id => _id;

    /// <summary>Moves the Box after its siblings, so it and every Element below it are drawn over them.</summary>
    /// <inheritdoc cref="Element.MoveToEnd"/>
    public void MoveToEnd() => _window.MoveElementToEnd(_id);

    /// <summary>Removes the Box and every Element below it.</summary>
    /// <inheritdoc cref="Element.Remove"/>
    public void Remove() => _window.RemoveElement(_id);

    /// <summary>Gets the Box as an Element, for code that works with any kind of Element.</summary>
    /// <param name="box">The Box.</param>
    /// <returns>A handle to the same Element.</returns>
    public static implicit operator Element(Box box) => new(box._window, box._id);

    /// <summary>Gets whether two handles refer to the same Box.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when both handles refer to the same Box of the same window.</returns>
    public static bool operator ==(Box left, Box right) => left.Equals(right);

    /// <summary>Gets whether two handles refer to different Boxes.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when the handles refer to different Boxes.</returns>
    public static bool operator !=(Box left, Box right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(Box other) => ReferenceEquals(_window, other._window) && _id == other._id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Box other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_window, _id);
}
