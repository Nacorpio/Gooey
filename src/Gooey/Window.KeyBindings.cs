using Gooey.Commands;
using Gooey.Input;

namespace Gooey;

/// <content>The Key Bindings of the window.</content>
public sealed partial class Window
{
    /// <summary>Resolves key reports against the Key Bindings, created when first needed.</summary>
    private KeyBindingRouter? _keyRouter;

    /// <summary>Gets or sets the Key Bindings that the window delivers key presses to, or <see langword="null"/> for none. The default is <see langword="null"/>.</summary>
    /// <remarks>
    /// <para>
    /// A key press that matches a binding invokes its Command in the window's <see cref="CommandRegistry"/>, with the arguments of the binding. The binding is looked up after the Interceptors and before the Behaviors of the focused Element, so an Interceptor can stop a shortcut. A binding in a scope that the focused Element, or an Element above it, names with a <see cref="KeyScopeBehavior"/> runs before the Behaviors and wins over a binding that applies everywhere. A binding that applies everywhere runs after the Behaviors, so a Behavior that handles the key keeps priority. The key is handled when a binding takes it.
    /// </para>
    /// <para>
    /// A chord of several strokes waits for the next stroke while a longer chord could still match; <see cref="PendingChord"/> says so. It is dropped when <see cref="KeyChordTimeout"/> passes or when a key arrives that does not continue it, and that key is not delivered. While an Element with a <see cref="TextInputBehavior"/> has focus, the keys of typing are not taken unless the binding sets <see cref="KeyBinding.AllowInTextInput"/>.
    /// </para>
    /// <para>
    /// A Command that is not registered, or that fails, is reported through <see cref="CommandFailed"/> and never thrown into input handling. Setting the property drops a waiting chord.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// window.Environment.Get&lt;CommandRegistry&gt;().Register&lt;SendMessage&gt;(command =&gt; composer.Send(command.Text));
    /// composer.AddBehavior(new KeyScopeBehavior("composer"));
    /// window.KeyBindings = KeyBindingSet.Load("""[{ "key": "Enter", "command": "message.send", "scope": "composer" }]""", window.Environment.Get&lt;CommandRegistry&gt;());
    /// </code>
    /// </example>
    public KeyBindingSet? KeyBindings
    {
        get => _keyRouter?.Set;
        set
        {
            VerifyUiThread();

            var router = KeyRouter;
            router.Cancel();
            router.Set = value;
        }
    }

    /// <summary>Gets or sets how long a chord of several strokes waits for its next stroke. The default is one second.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not greater than zero.</exception>
    public TimeSpan KeyChordTimeout
    {
        get => KeyRouter.Timeout;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);

            KeyRouter.Timeout = value;
        }
    }

    /// <summary>Gets the strokes pressed so far of a chord that waits for its next stroke, or <see langword="null"/> when none does.</summary>
    /// <remarks>An app shows it as a hint, such as <c>Ctrl+K was pressed, waiting for the second key of the chord</c>. It makes a chord each time it is read while one waits; <see cref="PendingChordChanged"/> says when to read it.</remarks>
    public KeyChord? PendingChord => _keyRouter?.Pending;

    /// <summary>Occurs when a chord starts waiting for its next stroke, and when it stops waiting because it completed, was cancelled or timed out.</summary>
    public event Action<Window>? PendingChordChanged;

    /// <summary>Occurs when a Command that a Key Binding invoked is not registered or fails.</summary>
    /// <remarks>It is raised on the UI thread, in place of an exception from input handling. Raising it allocates nothing.</remarks>
    public event CommandFailedHandler? CommandFailed;

    /// <summary>Gets the router of key reports, creating it when first needed.</summary>
    private KeyBindingRouter KeyRouter => _keyRouter ??= new(this);

    /// <summary>Tells the subscribers that the waiting chord changed.</summary>
    internal void RaisePendingChordChanged() => PendingChordChanged?.Invoke(this);

    /// <summary>Invokes the Command of a Key Binding, and reports a Command that is unknown or fails instead of throwing.</summary>
    /// <param name="binding">The binding that was pressed.</param>
    internal void InvokeKeyBinding(KeyBinding binding)
    {
        var registry = Environment.Get<CommandRegistry>();
        if (!registry.TryGetDescriptor(binding.Command, out _))
        {
            CommandFailed?.Invoke(this, new CommandFailure(binding, CommandFailureKind.UnknownCommand, null));

            return;
        }

        try
        {
            registry.Invoke(binding.Command, binding.Arguments);
        }
        catch (Exception exception)
        {
            CommandFailed?.Invoke(this, new CommandFailure(binding, CommandFailureKind.Failed, exception));
        }
    }
}
