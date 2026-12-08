using Gooey.Input;

namespace Gooey;

public readonly partial struct Element
{
    /// <summary>Finds the first Behavior of a type attached to the Element.</summary>
    /// <typeparam name="T">The type of the Behavior, such as <see cref="WheelScrollBehavior"/>.</typeparam>
    /// <returns>The Behavior, or <see langword="null"/> when the Element has none of that type.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public T? FindBehavior<T>()
        where T : Behavior => _window.FindBehavior<T>(_id);
}
