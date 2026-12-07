namespace Gooey;

/// <summary>A handle to an Element of any kind, which can hold child Elements and be removed.</summary>
/// <remarks>
/// <para>
/// A <see cref="Box"/> or a <see cref="Text"/> converts to an Element, so code can keep, return and remove Elements
/// without knowing their kind. Copying the handle does not copy the Element.
/// </para>
/// <para>
/// A parent draws before its children, and earlier siblings draw before later ones.
/// </para>
/// <para>
/// An Element is placed from the top-left corner of its parent, and a child of the window from the top-left corner of
/// the client area, so moving an Element moves its whole subtree. A child may lie partly or wholly outside its parent;
/// it is drawn all the same.
/// </para>
/// <para>
/// Removing an Element removes its whole subtree. A handle to a removed Element throws
/// <see cref="InvalidOperationException"/> when used, even after its storage holds a new Element.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var card = window.AddBox(new Rect(8f, 8f, 200f, 80f), Color.White, cornerRadius: 8f);
/// card.AddText(new Point(8f, 8f), "Hello", new Font("Segoe UI", 16f), Color.Black); // (16, 16) within the window.
///
/// Element element = card;
/// element.Remove();
/// </code>
/// </example>
public readonly partial struct Element : IEquatable<Element>
{
    /// <summary>The window that stores the Element.</summary>
    private readonly Window _window;

    /// <summary>The Element ID within the window.</summary>
    private readonly ElementId _id;

    /// <summary>Creates a handle to an Element stored by a window.</summary>
    /// <param name="window">The window that stores the Element.</param>
    /// <param name="id">The Element ID within the window.</param>
    internal Element(Window window, ElementId id)
    {
        _window = window;
        _id = id;
    }

    /// <summary>Adds a Box as the last child of the Element.</summary>
    /// <param name="bounds">The rectangle, in physical pixels from the top-left corner of the parent of the Box.</param>
    /// <param name="fill">The fill color.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels, where <c>0</c> draws square corners.</param>
    /// <returns>A handle that reads and changes the new Box.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cornerRadius"/> is negative or not a number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public Box AddBox(Rect bounds, Color fill, float cornerRadius = 0f) => _window.AddBoxTo(_id, bounds, fill, cornerRadius);

    /// <summary>Adds a Text as the last child of the Element.</summary>
    /// <param name="origin">The top-left corner of the Text, in physical pixels from the top-left corner of the parent of the Text.</param>
    /// <param name="content">The text.</param>
    /// <param name="font">The font, which must be installed on the operating system.</param>
    /// <param name="color">The text color.</param>
    /// <returns>A handle that reads and changes the new Text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The family of <paramref name="font"/> is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The size of <paramref name="font"/> is not a positive number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public Text AddText(Point origin, string content, Font font, Color color) => _window.AddTextTo(_id, origin, content, font, color);

    /// <summary>Gets or sets the font that the Texts below the Element take, unless they or an Element nearer to them set another. The default is <see langword="null"/>, which sets none.</summary>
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

    /// <summary>Gets or sets the text color that the Texts below the Element take, unless they or an Element nearer to them set another. The default is <see langword="null"/>, which sets none; a Text with none above it is black.</summary>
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

    /// <summary>Adds a Text that takes its font and color from the Elements above it, as the last child of the Element.</summary>
    /// <param name="origin">The top-left corner of the Text, in physical pixels from the top-left corner of the parent of the Text.</param>
    /// <param name="content">The text.</param>
    /// <returns>A handle that reads and changes the new Text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">No Element above the new Text sets <see cref="TextFont"/>, the Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public Text AddText(Point origin, string content) => _window.AddInheritingTextTo(_id, origin, content);

    /// <summary>Mounts a Component inside the Element, which runs it once.</summary>
    /// <typeparam name="TProps">The type of the props.</typeparam>
    /// <param name="component">The Component.</param>
    /// <param name="props">The props it is given.</param>
    /// <returns>The Element the Component built. Removing it unmounts the Component.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="component"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, the Component did not add exactly one Element and return it, or the method is called from a thread other than the UI thread.</exception>
    public Element Mount<TProps>(Component<TProps> component, TProps props) => _window.MountIn(_id, component, props);

    /// <summary>Applies the value of a Signal to a target now and after each change, until the Element is removed.</summary>
    /// <typeparam name="TTarget">The type of the target.</typeparam>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="signal">The Signal.</param>
    /// <param name="target">What <paramref name="apply"/> receives with each value, such as a handle to the Element.</param>
    /// <param name="apply">Applies a value. Make it <see langword="static"/> and reach what it changes through its first parameter.</param>
    /// <returns>The Binding, which ends when disposed. It also ends when the Element is removed, and when the Component that was running while it was made is unmounted.</returns>
    /// <remarks>
    /// <para>
    /// The methods generated for properties marked with <see cref="SignalBindableAttribute"/>, such as
    /// <c>BindFill</c> of a <see cref="Box"/>, call this method. Call it directly to bind something that is no property.
    /// </para>
    /// <para>
    /// A write from another thread is applied at the next frame boundary, if the Signal was created on the UI thread
    /// after the window.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// Element element = box;
    /// element.Bind(online, box, static (box, online) =&gt; box.Fill = online ? Color.White : Color.Black);
    /// </code>
    /// </example>
    /// <exception cref="ArgumentNullException"><paramref name="signal"/> or <paramref name="apply"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public IDisposable Bind<TTarget, TValue>(Signal<TValue> signal, TTarget target, Action<TTarget, TValue> apply) => _window.BindTo(_id, signal, target, apply);

    /// <summary>Gets or sets the top-left corner the Element is given, in physical pixels from the top-left corner of its parent, or of the client area for a child of the window. The default for a Group is <c>(0, 0)</c>.</summary>
    /// <remarks>
    /// <para>
    /// Every Element below moves with it, without running any Component again or shaping any Text again. For a Box this
    /// is the position in <see cref="Box.Bounds"/>, and for a Text it is <see cref="Text.Origin"/>.
    /// </para>
    /// <para>Under a parent with a <see cref="Layout"/> it is ignored, and <see cref="LayoutBounds"/> says where the Element is.</para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// var toolbar = window.AddGroup();
    /// toolbar.AddBox(new Rect(4f, 4f, 24f, 24f), Color.Black);
    /// toolbar.Position = new Point(0f, 48f); // The Box is now at (4, 52) within the window.
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public Point Position
    {
        get
        {
            var bounds = _window.Elements.Given(_id);

            return new Point(bounds.X, bounds.Y);
        }
        set => _window.SetGivenPosition(_id, value);
    }

    /// <summary>Gets where the top-left corner of the Element is within the window, in physical pixels from the top-left corner of the client area.</summary>
    /// <remarks>
    /// <para>It follows every change at once, before a frame draws it: a change that waits for layout is laid out first. Reading it allocates nothing once that is done.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the property is read from a thread other than the UI thread.</exception>
    public Point WindowPosition => _window.GetWindowPosition(_id);

    /// <summary>Gets the ID of the Element within its window.</summary>
    public ElementId Id => _id;

    /// <summary>Removes the Element and every Element below it, which unmounts the Components among them.</summary>
    /// <exception cref="InvalidOperationException">The Element was already removed, or the method is called from a thread other than the UI thread.</exception>
    public void Remove() => _window.RemoveElement(_id);

    /// <summary>Gets whether two handles refer to the same Element.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when both handles refer to the same Element of the same window.</returns>
    public static bool operator ==(Element left, Element right) => left.Equals(right);

    /// <summary>Gets whether two handles refer to different Elements.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when the handles refer to different Elements.</returns>
    public static bool operator !=(Element left, Element right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(Element other) => ReferenceEquals(_window, other._window) && _id == other._id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Element other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_window, _id);
}
