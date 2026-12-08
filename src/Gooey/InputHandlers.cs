using Gooey.Input;

namespace Gooey;

/// <summary>The Interceptors and Behaviors of one Element. The arrays are replaced and never changed, so a dispatch that holds them is not disturbed when a handler adds or removes another.</summary>
internal sealed class InputHandlers
{
    /// <summary>Handlers that are none.</summary>
    public static readonly InputHandlers Empty = new([], []);

    /// <summary>Creates handlers.</summary>
    /// <param name="interceptors">The Interceptors, in the order they run.</param>
    /// <param name="behaviors">The Behaviors, in the order they run.</param>
    private InputHandlers(InterceptorEntry[] interceptors, Behavior[] behaviors)
    {
        Interceptors = interceptors;
        Behaviors = behaviors;
    }

    /// <summary>Gets the Interceptors, in the order they run.</summary>
    public InterceptorEntry[] Interceptors { get; }

    /// <summary>Gets the Behaviors, in the order they run.</summary>
    public Behavior[] Behaviors { get; }

    /// <summary>Gets whether there are no handlers.</summary>
    public bool IsEmpty => Interceptors.Length == 0 && Behaviors.Length == 0;

    /// <summary>Makes handlers with one more Interceptor.</summary>
    /// <param name="interceptor">The Interceptor.</param>
    /// <returns>The new handlers.</returns>
    public InputHandlers WithInterceptor(InterceptorEntry interceptor) => new([.. Interceptors, interceptor], Behaviors);

    /// <summary>Makes handlers without an Interceptor.</summary>
    /// <param name="interceptor">The Interceptor.</param>
    /// <returns>The new handlers.</returns>
    public InputHandlers WithoutInterceptor(InterceptorEntry interceptor) => new([.. Interceptors.Where(other => !ReferenceEquals(other, interceptor))], Behaviors);

    /// <summary>Makes handlers with one more Behavior.</summary>
    /// <param name="behavior">The Behavior.</param>
    /// <returns>The new handlers.</returns>
    public InputHandlers WithBehavior(Behavior behavior) => new(Interceptors, [.. Behaviors, behavior]);

    /// <summary>Makes handlers without a Behavior.</summary>
    /// <param name="behavior">The Behavior.</param>
    /// <returns>The new handlers.</returns>
    public InputHandlers WithoutBehavior(Behavior behavior) => new(Interceptors, [.. Behaviors.Where(other => !ReferenceEquals(other, behavior))]);

    /// <summary>Finds whether a Behavior is among the handlers.</summary>
    /// <param name="behavior">The Behavior.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public bool HasBehavior(Behavior behavior) => Array.IndexOf(Behaviors, behavior) >= 0;
}
