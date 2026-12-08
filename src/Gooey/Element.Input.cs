using Gooey.Input;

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

    /// <summary>Attaches an Interceptor that sees Input Events of one case before the Behaviors of the Element, and of the Elements below it, and can handle them.</summary>
    /// <typeparam name="TInput">The case of Input Event, such as <see cref="PointerInput"/>.</typeparam>
    /// <param name="interceptor">The Interceptor. Make it <see langword="static"/> when it captures nothing.</param>
    /// <param name="label">The name that Input Event route records give the Interceptor, or <see langword="null"/> to name it by its case of Input Event.</param>
    /// <returns>The attachment, which ends when disposed, when the Element is removed, and when the Component that is running is unmounted.</returns>
    /// <remarks>
    /// <para>
    /// For an event whose target is this Element or below it, Interceptors run from the root down to the target, then
    /// Behaviors from the target up to the root. An Interceptor that calls <see cref="InputContext.Handle"/> keeps every
    /// later Interceptor and every Behavior from seeing the event.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="interceptor"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public IDisposable Intercept<TInput>(InputInterceptor<TInput> interceptor, string? label = null)
        where TInput : struct, IInputCase<TInput> => _window.AddInterceptor(_id, interceptor, label);

    /// <summary>Attaches a Behavior, which responds to Input Events for the Element and for the Elements below it, after those added before it.</summary>
    /// <typeparam name="T">The type of the Behavior.</typeparam>
    /// <param name="behavior">The Behavior, which belongs to this Element from now on.</param>
    /// <returns><paramref name="behavior"/>, so its state can be read.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="behavior"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Behavior is attached to an Element already, the Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public T AddBehavior<T>(T behavior)
        where T : Behavior => _window.AddBehavior(_id, behavior);

    /// <summary>Detaches a Behavior from the Element.</summary>
    /// <param name="behavior">The Behavior.</param>
    /// <returns><see langword="true"/> when the Behavior was attached to the Element.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="behavior"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public bool RemoveBehavior(Behavior behavior) => _window.RemoveBehavior(_id, behavior);
}
