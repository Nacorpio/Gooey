namespace Gooey.Input;

/// <summary>Implemented by a <see cref="Behavior"/> that wants to know when the Element it is attached to is enabled or disabled.</summary>
/// <remarks>
/// <para>
/// The window calls <see cref="OnEnabledChanged(bool)"/> on the Behaviors of an Element whose <see cref="Element.IsEnabled"/>
/// was set, and on those of every Element inside it, with whether the Element is enabled in the tree, so an Element
/// inside a disabled one hears that it is disabled. It allocates nothing. <see cref="PointerStateBehavior"/> and
/// <see cref="Focusable"/> implement it to set <see cref="InteractionState.Disabled"/>.
/// </para>
/// </remarks>
public interface IEnabledObserver
{
    /// <summary>Called when the Element the Behavior is attached to is enabled or disabled, or when an Element above it is.</summary>
    /// <param name="isEnabled"><see langword="true"/> when neither the Element nor an Element above it is disabled.</param>
    public void OnEnabledChanged(bool isEnabled);
}
