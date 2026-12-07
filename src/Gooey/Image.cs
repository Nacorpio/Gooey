namespace Gooey;

/// <summary>The primitive Element that draws a <see cref="Gooey.Picture"/> scaled into a rectangle with rounded corners, as one textured quad, added to a window with <see cref="Window.AddImage"/>.</summary>
/// <remarks>
/// <para>
/// An Image is a small handle to Element data that the window stores in contiguous arrays (ADR-0003). Copying it copies
/// the handle, not the Element, so every copy reads and changes the same Image.
/// </para>
/// <para>
/// The picture fills <see cref="Bounds"/>, whatever its own size, so an app that must keep the aspect ratio gives
/// bounds of that ratio. Images that show the same picture share one upload to the GPU.
/// </para>
/// <para>
/// An Image can hold child Elements. Once it is removed, with <see cref="Remove"/> or with an Element above it, every
/// member of its handles that reads or changes it throws <see cref="InvalidOperationException"/>.
/// </para>
/// <para>
/// Changing a property to a new value, or replacing the pixels of the picture, presents one frame; setting the value a
/// property already has presents none. An Image may only be changed on its window's UI thread.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var picture = window.Environment.Get&lt;IPictureDecoder&gt;().DecodeFile("portrait.png");
/// var image = window.AddImage(new Rect(8f, 8f, 48f, 48f), picture, cornerRadius: 24f);
/// image.Bounds = new Rect(8f, 8f, 96f, 96f);
/// </code>
/// </example>
public readonly partial struct Image : IEquatable<Image>
{
    /// <summary>The window that stores the Image.</summary>
    private readonly Window _window;

    /// <summary>The Element ID within the window.</summary>
    private readonly ElementId _id;

    /// <summary>Creates a handle to an Image stored by a window.</summary>
    /// <param name="window">The window that stores the Image.</param>
    /// <param name="id">The Element ID within the window.</param>
    internal Image(Window window, ElementId id)
    {
        _window = window;
        _id = id;
    }

    /// <summary>Gets or sets the rectangle the Image is given to scale the picture into, in physical pixels from the top-left corner of the parent.</summary>
    /// <remarks>
    /// <para>
    /// Under a parent with a layout the position is ignored, and a width or height of <c>0</c> takes that of the picture.
    /// <see cref="LayoutBounds"/> says where the Image really is.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public Rect Bounds
    {
        get => _window.Elements.Given(_id);
        set => _window.SetGivenBounds(_id, value);
    }

    /// <inheritdoc cref="Element.LayoutBounds"/>
    public Rect LayoutBounds => _window.GetLayoutBounds(_id);

    /// <summary>Gets or sets the picture that is shown.</summary>
    /// <exception cref="ArgumentNullException">The property is set to <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public Picture Picture
    {
        get => _window.Elements.Picture(_id);
        set => _window.SetImagePicture(_id, value);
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

    /// <summary>Gets where the top-left corner of the Image is within the window, in physical pixels from the top-left corner of the client area.</summary>
    /// <exception cref="InvalidOperationException">The property is read from a thread other than the UI thread, or the Image was removed.</exception>
    public Point WindowPosition => _window.GetWindowPosition(_id);

    /// <summary>Gets the ID of the Image within its window.</summary>
    public ElementId Id => _id;

    /// <summary>Adds a Box as the last child of the Image.</summary>
    /// <inheritdoc cref="Element.AddBox"/>
    public Box AddBox(Rect bounds, Color fill, float cornerRadius = 0f) => _window.AddBoxTo(_id, bounds, fill, cornerRadius);

    /// <summary>Adds a Text as the last child of the Image.</summary>
    /// <inheritdoc cref="Element.AddText(Point, string, Font, Color)"/>
    public Text AddText(Point origin, string content, Font font, Color color) => _window.AddTextTo(_id, origin, content, font, color);

    /// <summary>Adds a Text that takes its font and color from the Elements above it, as the last child of the Image.</summary>
    /// <inheritdoc cref="Element.AddText(Point, string)"/>
    public Text AddText(Point origin, string content) => _window.AddInheritingTextTo(_id, origin, content);

    /// <summary>Adds an Image as the last child of the Image.</summary>
    /// <inheritdoc cref="Element.AddImage"/>
    public Image AddImage(Rect bounds, Picture picture, float cornerRadius = 0f) => _window.AddImageTo(_id, bounds, picture, cornerRadius);

    /// <summary>Adds a Group as the last child of the Image.</summary>
    /// <inheritdoc cref="Element.AddGroup"/>
    public Element AddGroup() => _window.AddGroupTo(_id);

    /// <summary>Mounts a Component inside the Image.</summary>
    /// <inheritdoc cref="Element.Mount"/>
    public Element Mount<TProps>(Component<TProps> component, TProps props) => _window.MountIn(_id, component, props);

    /// <summary>Shows one child Component inside the Image for each item of a Signal Collection.</summary>
    /// <inheritdoc cref="Element.MountEach"/>
    public Element MountEach<TItem>(SignalCollection<TItem> items, Component<TItem> component) => _window.MountEachIn(_id, items, component);

    /// <summary>Shows one child Component inside the Image for each item of a Signal Collection, but builds only the children in view.</summary>
    /// <inheritdoc cref="Element.MountVirtual"/>
    public Element MountVirtual<TItem>(SignalCollection<TItem> items, Component<VirtualItem<TItem>> component, IVirtualizingLayout? layout = null) => _window.MountVirtualIn(_id, items, component, layout);

    /// <summary>Moves the Image after its siblings, so it and every Element below it are drawn over them.</summary>
    /// <inheritdoc cref="Element.MoveToEnd"/>
    public void MoveToEnd() => _window.MoveElementToEnd(_id);

    /// <summary>Removes the Image and every Element below it.</summary>
    /// <inheritdoc cref="Element.Remove"/>
    public void Remove() => _window.RemoveElement(_id);

    /// <summary>Gets the Image as an Element, for code that works with any kind of Element.</summary>
    /// <param name="image">The Image.</param>
    /// <returns>A handle to the same Element.</returns>
    public static implicit operator Element(Image image) => new(image._window, image._id);

    /// <summary>Gets whether two handles refer to the same Image.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when both handles refer to the same Image of the same window.</returns>
    public static bool operator ==(Image left, Image right) => left.Equals(right);

    /// <summary>Gets whether two handles refer to different Images.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when the handles refer to different Images.</returns>
    public static bool operator !=(Image left, Image right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(Image other) => ReferenceEquals(_window, other._window) && _id == other._id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Image other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_window, _id);
}
