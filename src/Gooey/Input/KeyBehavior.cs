namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that responds to keyboard reports only.</summary>
/// <remarks>
/// <para>
/// It sees the keys of the focused Element and of every Element inside the one it is attached to, because a key bubbles
/// up from the focused Element.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// public sealed class Submits : KeyBehavior
/// {
///     /// &lt;inheritdoc/&gt;
///     protected override void OnKey(in KeyInput key, ref InputContext context)
///     {
///         if (key.Kind == KeyEventKind.Down &amp;&amp; key.Key == Key.Enter)
///             context.Handle();
///     }
/// }
/// </code>
/// </example>
public abstract class KeyBehavior : Behavior
{
    /// <inheritdoc/>
    public sealed override void Handle(in InputEvent input, ref InputContext context)
    {
        if (input.TryGetValue(out KeyInput key))
            OnKey(key, ref context);
    }

    /// <summary>Handles a keyboard report.</summary>
    /// <param name="key">The report.</param>
    /// <param name="context">Where the event is on its route, and the way to stop it.</param>
    protected abstract void OnKey(in KeyInput key, ref InputContext context);
}
