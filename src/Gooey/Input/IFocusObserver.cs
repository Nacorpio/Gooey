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
}
