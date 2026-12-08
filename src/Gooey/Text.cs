namespace Gooey;

/// <summary>The primitive Element that draws text in lines, shaped with HarfBuzz and drawn from the Glyph Atlas, added to a window with <see cref="Window.AddText"/>.</summary>
/// <remarks>
/// <para>
/// A Text is a small handle to Element data that the window stores in contiguous arrays (ADR-0003). Copying it copies
/// the handle, not the Element, so every copy reads and changes the same Text.
/// </para>
/// <para>
/// A Text can hold child Elements. Once it is removed, with <see cref="Remove"/> or with an Element above it, every
/// member of its handles that reads or changes it throws <see cref="InvalidOperationException"/>.
/// </para>
/// <para>
/// Under a parent with a layout, a Text takes the width the layout gives it, breaks into lines that fit and is as high as
/// those lines, so what follows it moves down as it grows. A Text without a layout above it is as wide as its content.
/// A line break character ends a line either way. <see cref="Wrapping"/> keeps a Text on one line.
/// </para>
/// <para>
/// Lines end where the <see cref="Window.LineBreaker"/> allows, by default as Unicode line breaking (UAX 14) says, and
/// never inside a grapheme cluster. A word wider than the Text on its own is broken between grapheme clusters. The
/// spaces that end a line take no room. Every line starts at the left edge; the words of a right-to-left paragraph
/// follow each other from right to left, but the Unicode bidirectional algorithm is not applied beyond that.
/// </para>
/// <para>
/// A tab is drawn as one space.
/// </para>
/// <para>
/// Characters the font lacks, such as Chinese characters and symbols in a Latin font, are drawn from fallback fonts
/// that <see cref="Window.FontFallback"/> chooses. They share the baseline of their line, which grows to the tallest
/// ascender and the deepest descender of the fonts it uses, and each stretch of one font on a line is a Glyph Run of its
/// own.
/// </para>
/// <para>
/// Emoji are drawn in color by a color font of the Fallback Chain, whatever the font of the Text, and the color of the
/// Text does not tint them; only its opacity fades them. A sequence such as a flag, a skin tone or a joined family comes
/// from one font, which draws it as one picture where it has one.
/// </para>
/// <para>
/// The text is shaped before the next frame when <see cref="Content"/>, <see cref="Font"/> or <see cref="Wrapping"/>
/// changes, one word at a time where it wraps, and words at an unchanged beginning of the content are not shaped again.
/// Another width, <see cref="Color"/> or <see cref="Origin"/> reuses the shaped glyphs, and no other Text is shaped
/// again. A change to some lines redraws those lines only. Changing a property to a new value presents one frame; setting
/// the value it already has presents none. A Text may only be changed on its window's UI thread.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var text = window.AddText(new Point(8f, 8f), "Hello, world", new Font("Segoe UI", 16f), Color.Black);
/// text.Content = "Goodbye";
/// </code>
/// </example>
public readonly partial struct Text : IEquatable<Text>
{
    /// <summary>The window that stores the Text.</summary>
    private readonly Window _window;

    /// <summary>The Element ID within the window.</summary>
    private readonly ElementId _id;

    /// <summary>Creates a handle to a Text stored by a window.</summary>
    /// <param name="window">The window that stores the Text.</param>
    /// <param name="id">The Element ID within the window.</param>
    internal Text(Window window, ElementId id)
    {
        _window = window;
        _id = id;
    }

    /// <summary>Gets or sets the text, whose line break characters end lines unless <see cref="Wrapping"/> says otherwise.</summary>
    /// <exception cref="ArgumentNullException">The property is set to <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public string Content
    {
        get => _window.Elements.Content(_id);
        set => _window.SetTextContent(_id, value);
    }

    /// <summary>Gets or sets whether the Text breaks into lines or stays on one. The default is <see cref="TextWrapping.Wrap"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to no value of <see cref="TextWrapping"/>.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public TextWrapping Wrapping
    {
        get => _window.Elements.Wrapping(_id);
        set => _window.SetTextWrapping(_id, value);
    }

    /// <summary>Gets or sets the font, which must be installed on the operating system.</summary>
    /// <exception cref="ArgumentException">The property is set to a font whose family is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a font whose size is not positive.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public Font Font
    {
        get => _window.Elements.Font(_id);
        set => _window.SetTextFont(_id, value);
    }

    /// <summary>Gets or sets the text color. Setting it gives the Text a color of its own, which the Elements above it no longer change.</summary>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public Color Color
    {
        get => _window.Elements.Fill(_id);
        set => _window.SetTextColor(_id, value);
    }

    /// <summary>Makes the Text take its font from the Elements above it again, after it was given one of its own.</summary>
    /// <exception cref="InvalidOperationException">No Element above the Text sets <see cref="Element.TextFont"/>, or the method is called from a thread other than the UI thread.</exception>
    public void ResetFont() => _window.ResetTextFont(_id);

    /// <summary>Makes the Text take its color from the Elements above it again, after it was given one of its own. Without a color above it, the Text is black.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void ResetColor() => _window.ResetTextColor(_id);

    /// <summary>Gets or sets the top-left corner the Text is given, in physical pixels from the top-left corner of the parent, or of the client area for a child of the window.</summary>
    /// <remarks>
    /// <para>A new origin moves every Element below the Text with it. Under a parent with a layout it is ignored.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    [SignalBindable]
    public Point Origin
    {
        get
        {
            var bounds = _window.Elements.Given(_id);

            return new Point(bounds.X, bounds.Y);
        }
        set => _window.SetGivenPosition(_id, value);
    }

    /// <summary>Gets the rectangle of the Text: its <see cref="Origin"/>, which is measured from the parent, the width of its longest line, and the height of its lines, each from the tallest ascender to the deepest descender of its fonts and rounded up to whole pixels but for the last.</summary>
    /// <remarks>
    /// <para>Under a parent with a layout it is the rectangle the layout gave the Text.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The text or font changed since the last frame, or a change waits for layout, and the property is read from a thread other than the UI thread.</exception>
    public Rect Bounds => _window.GetShapedBounds(_id);

    /// <summary>Adds a Box as the last child of the Text.</summary>
    /// <inheritdoc cref="Element.AddBox"/>
    public Box AddBox(Rect bounds, Color fill, float cornerRadius = 0f) => _window.AddBoxTo(_id, bounds, fill, cornerRadius);

    /// <summary>Adds a Text as the last child of the Text.</summary>
    /// <inheritdoc cref="Element.AddText(Point, string, Font, Color)"/>
    public Text AddText(Point origin, string content, Font font, Color color) => _window.AddTextTo(_id, origin, content, font, color);

    /// <summary>Mounts a Component inside the Text.</summary>
    /// <inheritdoc cref="Element.Mount"/>
    public Element Mount<TProps>(Component<TProps> component, TProps props) => _window.MountIn(_id, component, props);

    /// <inheritdoc cref="Element.WindowPosition"/>
    /// <summary>Gets where the top-left corner of the Text is within the window, in physical pixels from the top-left corner of the client area.</summary>
    public Point WindowPosition => _window.GetWindowPosition(_id);

    /// <summary>Gets the ID of the Text within its window.</summary>
    public ElementId Id => _id;

    /// <summary>Moves the Text after its siblings, so it and every Element below it are drawn over them.</summary>
    /// <inheritdoc cref="Element.MoveToEnd"/>
    public void MoveToEnd() => _window.MoveElementToEnd(_id);

    /// <summary>Removes the Text and every Element below it.</summary>
    /// <inheritdoc cref="Element.Remove"/>
    public void Remove() => _window.RemoveElement(_id);

    /// <summary>Gets the Text as an Element, for code that works with any kind of Element.</summary>
    /// <param name="text">The Text.</param>
    /// <returns>A handle to the same Element.</returns>
    public static implicit operator Element(Text text) => new(text._window, text._id);

    /// <summary>Gets whether two handles refer to the same Text.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when both handles refer to the same Text of the same window.</returns>
    public static bool operator ==(Text left, Text right) => left.Equals(right);

    /// <summary>Gets whether two handles refer to different Texts.</summary>
    /// <param name="left">The first handle.</param>
    /// <param name="right">The second handle.</param>
    /// <returns><see langword="true"/> when the handles refer to different Texts.</returns>
    public static bool operator !=(Text left, Text right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(Text other) => ReferenceEquals(_window, other._window) && _id == other._id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Text other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_window, _id);
}
