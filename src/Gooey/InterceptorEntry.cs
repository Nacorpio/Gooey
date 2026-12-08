using Gooey.Input;

namespace Gooey;

/// <summary>An Interceptor attached to an Element, which ends when disposed, when its Element is removed, and when the Component that attached it is unmounted.</summary>
/// <param name="window">The window.</param>
/// <param name="element">The Element the Interceptor is attached to.</param>
internal abstract class InterceptorEntry(Window window, ElementId element) : IDisposable
{
    /// <summary>Whether the Interceptor was removed.</summary>
    private bool _isEnded;

    /// <summary>Runs the Interceptor when the Input Event is of the case it asks about.</summary>
    /// <param name="input">The Input Event.</param>
    /// <param name="context">The context.</param>
    public abstract void Invoke(in InputEvent input, ref InputContext context);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isEnded)
            return;

        window.VerifyUiThread();
        _isEnded = true;
        window.Elements.RemoveInterceptor(element, this);
    }
}

/// <summary>An Interceptor of one case of Input Event.</summary>
/// <typeparam name="TInput">The case.</typeparam>
/// <param name="window">The window.</param>
/// <param name="element">The Element the Interceptor is attached to.</param>
/// <param name="interceptor">The Interceptor.</param>
internal sealed class InterceptorEntry<TInput>(Window window, ElementId element, InputInterceptor<TInput> interceptor) : InterceptorEntry(window, element)
    where TInput : struct, IInputCase<TInput>
{
    /// <inheritdoc/>
    public override void Invoke(in InputEvent input, ref InputContext context)
    {
        if (TInput.TryGet(input, out var value))
            interceptor(value, ref context);
    }
}
