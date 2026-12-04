namespace Gooey;

/// <summary>An exception thrown while a window applied a Hot Reload update.</summary>
/// <param name="Component">The Component that was being mounted again, or <see langword="null"/> when the <see cref="HotReload.Strategy"/> threw.</param>
/// <param name="Exception">The exception, from the Component, from its cleanup or from the Strategy.</param>
public sealed record HotReloadFailure(Delegate? Component, Exception Exception)
{
    /// <inheritdoc/>
    public override string ToString() =>
        Component is null
            ? $"Choosing the affected Components failed. {Exception}"
            : $"The Component {Component.Method.DeclaringType?.Name}.{Component.Method.Name} failed. {Exception}";
}
