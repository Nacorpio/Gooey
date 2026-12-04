namespace Gooey;

/// <summary>A connection that applies the values of a Signal to an Element, until it is disposed or the Element is removed.</summary>
/// <param name="window">The window that stores the Element.</param>
/// <param name="element">The Element.</param>
/// <remarks>
/// <para>The Element store keeps the Binding alive, because a Signal holds its targets weakly.</para>
/// </remarks>
internal abstract class Binding(Window window, ElementId element) : IDisposable
{
    /// <summary>Whether the Binding has ended.</summary>
    private bool _isEnded;

    /// <summary>Gets the Element the Binding ends with.</summary>
    public ElementId Element => element;

    /// <summary>Gets or sets the Binding of the same Element made after this one.</summary>
    public Binding? Previous { get; set; }

    /// <summary>Gets or sets the Binding of the same Element made before this one.</summary>
    public Binding? Next { get; set; }

    /// <summary>Gets or sets the subscription to the Signal.</summary>
    public IDisposable? Subscription { get; set; }

    /// <summary>Ends the Binding. Ending it again does nothing.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Dispose()
    {
        if (_isEnded)
            return;

        window.VerifyUiThread();
        _isEnded = true;
        Subscription?.Dispose();
        window.Elements.DetachBinding(this);
    }
}

/// <summary>A Binding that applies each value through a method that receives a target.</summary>
/// <typeparam name="TTarget">The type of the target.</typeparam>
/// <typeparam name="TValue">The type of the value.</typeparam>
/// <param name="window">The window that stores the Element.</param>
/// <param name="element">The Element.</param>
/// <param name="target">What <paramref name="apply"/> receives with each value.</param>
/// <param name="apply">Applies a value.</param>
internal sealed class Binding<TTarget, TValue>(Window window, ElementId element, TTarget target, Action<TTarget, TValue> apply)
    : Binding(window, element)
{
    /// <summary>Applies a new value of the Signal.</summary>
    /// <param name="value">The value.</param>
    public void Apply(TValue value) => apply(target, value);
}
