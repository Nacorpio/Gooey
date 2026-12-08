namespace Gooey;

public readonly partial struct Element
{
    /// <summary>Gets or sets whether pointer input can hit the Element. The default is <see langword="true"/>.</summary>
    /// <remarks>
    /// <para>
    /// A purely visual Element, such as a shadow or a label over a button, sets it to <see langword="false"/> so input goes to
    /// the Element below it. The Elements inside it are still hit where they are, as with <c>pointer-events: none</c> in CSS.
    /// A transparent Element that takes input is hit like any other.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public bool IsHitTestable
    {
        get => _window.Elements.IsHitTestable(_id);
        set => _window.SetHitTestable(_id, value);
    }
}
