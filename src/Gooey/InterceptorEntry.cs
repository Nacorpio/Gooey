using Gooey.Input;

namespace Gooey;

/// <summary>An Interceptor attached to an Element, which ends when disposed, when its Element is removed, and when the Component that attached it is unmounted.</summary>
/// <param name="window">The window.</param>
/// <param name="element">The Element the Interceptor is attached to.</param>
/// <param name="label">The name route records give the Interceptor, or <see langword="null"/> for the default.</param>
internal abstract class InterceptorEntry(Window window, ElementId element, string? label) : IDisposable
{
    /// <summary>Whether the Interceptor was removed.</summary>
    private bool _isEnded;

    /// <summary>Gets the name route records give the Interceptor.</summary>
    public string Label => label ?? DefaultLabel;

    /// <summary>Gets the name route records give the Interceptor when the app set none.</summary>
    protected abstract string DefaultLabel { get; }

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
/// <param name="label">The name route records give the Interceptor, or <see langword="null"/> for the default.</param>
internal sealed class InterceptorEntry<TInput>(Window window, ElementId element, InputInterceptor<TInput> interceptor, string? label) : InterceptorEntry(window, element, label)
    where TInput : struct, IInputCase<TInput>
{
    /// <inheritdoc/>
    protected override string DefaultLabel => "Interceptor<" + typeof(TInput).Name + ">";

    /// <inheritdoc/>
    public override void Invoke(in InputEvent input, ref InputContext context)
    {
        if (TInput.TryGet(input, out var value))
            interceptor(value, ref context);
    }
}
