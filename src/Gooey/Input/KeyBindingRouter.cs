using Gooey.Commands;

namespace Gooey.Input;

/// <summary>Resolves the key reports of a window against its Key Bindings and invokes the Commands they name.</summary>
/// <remarks>
/// <para>
/// The window calls <see cref="Begin"/> after the Interceptors and before the Behaviors, and <see cref="End"/> after the Behaviors. A binding in a scope that is on the path of the focused Element runs in <see cref="Begin"/>. A binding that applies everywhere waits for <see cref="End"/>, so a Behavior that handles the key keeps priority over it. Resolving allocates nothing.
/// </para>
/// </remarks>
/// <param name="window">The window.</param>
internal sealed class KeyBindingRouter(Window window)
{
    /// <summary>What <see cref="End"/> still has to do for the key that <see cref="Begin"/> saw.</summary>
    private enum Deferred : byte
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Invoke <see cref="_deferredBinding"/>.</summary>
        Invoke,

        /// <summary>Wait for the next stroke of a chord.</summary>
        Prefix,
    }

    /// <summary>The strokes of the chord that waits for its next stroke, followed by the stroke being resolved.</summary>
    private KeyStroke[] _strokes = new KeyStroke[8];

    /// <summary>The number of strokes that wait.</summary>
    private int _count;

    /// <summary>The time on the Animation Clock after which the waiting chord is dropped.</summary>
    private TimeSpan _deadline;

    /// <summary>The Wake-up that drops the waiting chord, created when first needed.</summary>
    private WakeUp? _timeout;

    /// <summary>Whether the character report that follows the key that was just taken is to be taken as well.</summary>
    private bool _swallowCharacter;

    /// <summary>What <see cref="End"/> has to do.</summary>
    private Deferred _deferred;

    /// <summary>The binding to invoke when <see cref="_deferred"/> is <see cref="Deferred.Invoke"/>.</summary>
    private KeyBinding? _deferredBinding;

    /// <summary>Gets or sets the Key Bindings, or <see langword="null"/> for none.</summary>
    public KeyBindingSet? Set { get; set; }

    /// <summary>Gets or sets how long a chord waits for its next stroke.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Gets the strokes pressed so far of a chord that waits, or <see langword="null"/> when none does.</summary>
    /// <returns>The chord.</returns>
    public KeyChord? Pending
    {
        get
        {
            ExpireIfDue();

            return _count == 0 ? null : new KeyChord(_strokes.AsSpan(0, _count));
        }
    }

    /// <summary>Drops the waiting chord, when there is one.</summary>
    public void Cancel()
    {
        if (_count == 0)
            return;

        _count = 0;
        _timeout?.Cancel();
        window.RaisePendingChordChanged();
    }

    /// <summary>Resolves a key report after the Interceptors, and runs the binding of a scope on the path of the focused Element.</summary>
    /// <param name="key">The report.</param>
    /// <param name="route">The route from the root to the target.</param>
    /// <param name="count">The number of Elements on the route.</param>
    /// <param name="context">The context, which is told to handle the event when a binding took the key.</param>
    public void Begin(in KeyInput key, ElementId[] route, int count, ref InputContext context)
    {
        _deferred = Deferred.None;
        if (Set is not { } set)
            return;

        if (key.Kind == KeyEventKind.Character)
        {
            if (_swallowCharacter)
                context.Handle();

            _swallowCharacter = false;

            return;
        }

        if (key.Kind == KeyEventKind.Up)
        {
            _swallowCharacter = false;

            return;
        }

        _swallowCharacter = false;
        if (key.Key is Key.None or Key.Unknown or (>= Key.Shift and <= Key.ScrollLock))
            return;

        ExpireIfDue();
        if (_count == _strokes.Length)
            Array.Resize(ref _strokes, _count * 2);

        _strokes[_count] = key.Stroke;
        var strokes = new ReadOnlySpan<KeyStroke>(_strokes, 0, _count + 1);
        var isTyping = _count == 0 && IsTyping(key) && TakesText(route[count - 1]);

        for (var i = count - 1; i >= 0; i--)
        {
            if (ScopeOf(route[i]) is { } scope && set.TryResolveIn(scope, strokes, out var scoped) && (!isTyping || scoped.AllowInTextInput))
            {
                Take(ref context);
                window.InvokeKeyBinding(scoped);

                return;
            }
        }

        if (!isTyping)
        {
            for (var i = count - 1; i >= 0; i--)
            {
                if (ScopeOf(route[i]) is { } scope && set.IsPrefixIn(scope, strokes))
                {
                    Wait(ref context);

                    return;
                }
            }
        }

        if (set.TryResolveIn(null, strokes, out var global) && (!isTyping || global.AllowInTextInput))
        {
            _deferred = Deferred.Invoke;
            _deferredBinding = global;
        }
        else if (!isTyping && set.IsPrefixIn(null, strokes))
        {
            _deferred = Deferred.Prefix;
        }
        else if (_count > 0)
        {
            // A key that is not the next stroke ends the chord and is not typed, as in editors.
            Cancel();
            _swallowCharacter = true;
            context.Handle();
        }
    }

    /// <summary>Runs the binding that applies everywhere, or waits for the next stroke, when no Behavior handled the key.</summary>
    /// <param name="context">The context, which is told to handle the event when a binding took the key.</param>
    public void End(ref InputContext context)
    {
        var deferred = _deferred;
        _deferred = Deferred.None;
        if (deferred == Deferred.None)
            return;

        if (context.IsHandled)
        {
            Cancel();
            _deferredBinding = null;

            return;
        }

        if (deferred == Deferred.Prefix)
        {
            Wait(ref context);

            return;
        }

        var binding = _deferredBinding!;
        _deferredBinding = null;
        Take(ref context);
        window.InvokeKeyBinding(binding);
    }

    /// <summary>Ends the waiting chord, and takes the key.</summary>
    /// <param name="context">The context.</param>
    private void Take(ref InputContext context)
    {
        Cancel();
        _swallowCharacter = true;
        context.Handle();
    }

    /// <summary>Keeps the stroke that was resolved as the next stroke of a chord that waits, and takes the key.</summary>
    /// <param name="context">The context.</param>
    private void Wait(ref InputContext context)
    {
        _count++;
        _deadline = window.AnimationClock.Now + Timeout;
        (_timeout ??= window.AnimationClock.CreateWakeUp(this, static (router, _) => router.Cancel())).Schedule(Timeout);
        _swallowCharacter = true;
        context.Handle();
        window.RaisePendingChordChanged();
    }

    /// <summary>Drops the waiting chord when its time ran out.</summary>
    private void ExpireIfDue()
    {
        if (_count > 0 && window.AnimationClock.Now >= _deadline)
            Cancel();
    }

    /// <summary>Checks whether a key is part of typing text: it has no Ctrl, Alt or Meta, and is not a function key, Escape or another key that types nothing.</summary>
    /// <param name="key">The report.</param>
    /// <returns><see langword="true"/> when an Element that takes text uses the key.</returns>
    private static bool IsTyping(in KeyInput key) =>
        (key.Modifiers & (KeyModifiers.Ctrl | KeyModifiers.Alt | KeyModifiers.Meta)) == 0
        && key.Key is not (>= Key.F1 and <= Key.F24 or Key.Escape or Key.Insert or Key.PrintScreen or Key.Pause or Key.ContextMenu);

    /// <summary>Checks whether an Element takes text.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when it has a <see cref="TextInputBehavior"/>.</returns>
    private bool TakesText(ElementId id)
    {
        if (window.Elements.HandlersOf(id) is not { } handlers)
            return false;

        foreach (var behavior in handlers.Behaviors)
        {
            if (behavior is TextInputBehavior)
                return true;
        }

        return false;
    }

    /// <summary>Finds the scope an Element names.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The scope name, or <see langword="null"/> when the Element has no <see cref="KeyScopeBehavior"/>.</returns>
    private string? ScopeOf(ElementId id)
    {
        if (window.Elements.HandlersOf(id) is not { } handlers)
            return null;

        foreach (var behavior in handlers.Behaviors)
        {
            if (behavior is KeyScopeBehavior scope)
                return scope.Name;
        }

        return null;
    }
}
