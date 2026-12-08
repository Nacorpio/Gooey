namespace Gooey.Input;

/// <summary>Implemented by a <see cref="Behavior"/> that wants to know when the Element it is attached to gains or loses focus.</summary>
/// <remarks>
/// <para>
/// The window calls <see cref="OnFocusChanged(bool)"/> on the Behaviors of the Element that lost focus and of the one that
/// gained it, and on no others. It allocates nothing. To follow focus anywhere in the window, subscribe to
/// <see cref="Window.FocusChanged"/> instead.
/// </para>
/// </remarks>
public interface IFocusObserver
{
    /// <summary>Called when the Element the Behavior is attached to gains or loses focus.</summary>
    /// <param name="isFocused"><see langword="true"/> when the Element gained focus.</param>
    public void OnFocusChanged(bool isFocused);

    /// <summary>Called when the focus ring of the Element the Behavior is attached to should show or hide.</summary>
    /// <param name="isVisible"><see langword="true"/> when the Element has focus and the ring should show, because the keyboard was used last or the Element takes text.</param>
    /// <remarks>The window calls it right after <see cref="OnFocusChanged(bool)"/> when the Element gains focus, and again when the keyboard or the pointer is used. It does nothing by default.</remarks>
    public void OnFocusVisibleChanged(bool isVisible)
    {
    }

    /// <summary>Called when the window becomes the active window or stops being it, while the Element the Behavior is attached to has focus.</summary>
    /// <param name="isActive"><see langword="true"/> when the window is the active window.</param>
    /// <remarks>The Element keeps focus while the window is inactive. It does nothing by default.</remarks>
    public void OnWindowActiveChanged(bool isActive)
    {
    }
}
