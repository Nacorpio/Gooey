namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that names a scope for the Key Bindings of the Element it is attached to and of every Element inside it.</summary>
/// <remarks>
/// <para>
/// A Key Binding with a scope applies when the focused Element, or an Element above it, has a <see cref="KeyScopeBehavior"/> of that name. The innermost scope wins, and a binding in a scope wins over a binding that applies everywhere. It handles no Input Event itself.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// composer.AddBehavior(new KeyScopeBehavior("composer"));
/// </code>
/// </example>
/// <param name="name">The scope name, such as <c>composer</c>.</param>
public sealed class KeyScopeBehavior(string name) : Behavior
{
    /// <summary>Gets the scope name, which a Key Binding names in its <c>scope</c>.</summary>
    public string Name { get; } = !string.IsNullOrEmpty(name) ? name : throw new ArgumentException("A scope needs a name.", nameof(name));

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
    }
}
