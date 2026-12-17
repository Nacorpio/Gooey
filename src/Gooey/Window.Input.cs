using Gooey.Diagnostics;
using Gooey.Input;

namespace Gooey;

public sealed partial class Window
{
    /// <summary>The Element the pointer is over, or <see langword="null"/>.</summary>
    private ElementId? _pointerTarget;

    /// <summary>The route of the Input Event that is being dispatched, which is reused by every dispatch.</summary>
    private ElementId[] _route = new ElementId[16];

    /// <summary>The log that is recording routes, or <see langword="null"/> while none is, so the dispatch pays one comparison per event.</summary>
    private volatile InputRouteLog? _recordingRoute;

    /// <summary>Gets the record of the routes of recent Input Events, which records nothing until <see cref="InputRouteLog.Start"/> is called.</summary>
    public InputRouteLog InputRoute => _inputRoute ??= new InputRouteLog(this);

    /// <summary>The log of routes, created when first asked for.</summary>
    private InputRouteLog? _inputRoute;

    /// <summary>Makes the dispatch record into a log, or stop recording.</summary>
    /// <param name="log">The log, or <see langword="null"/> to stop.</param>
    internal void SetRecordingRoute(InputRouteLog? log) => _recordingRoute = log;

    /// <summary>Gets the Element the last pointer Input Event was over, or <see langword="null"/> when the pointer is over no Element or has left the window.</summary>
    /// <remarks>It is the Element of the last frame that was drawn, so it can differ from the Elements as they are now until the next frame.</remarks>
    public Element? PointerTarget => _pointerTarget is { } id && Elements.IsAlive(id) ? new Element(this, id) : null;

    /// <summary>Gets the Element that holds every other Element of the window, to attach Interceptors and Behaviors that see every Input Event of the window.</summary>
    /// <remarks>It has no size or looks of its own, and cannot be removed.</remarks>
    public Element Root => new(this, ElementId.Root);

    /// <summary>Finds the topmost Element that takes input at a point.</summary>
    /// <param name="position">The point, in physical pixels from the top-left corner of the client area.</param>
    /// <returns>The Element, or <see langword="null"/> over empty window area.</returns>
    /// <remarks>
    /// <para>
    /// The answer is what the last frame drew: the Element drawn last at the point wins, so stacking order and z-index
    /// decide, and the point must be inside the rounded corners of a Box. An Element with <see cref="Element.IsHitTestable"/>
    /// set to <see langword="false"/> is passed over. The part of an Element outside the clip of an ancestor, rounded
    /// corners included, is not hit, and neither is an item of a virtualized list that is not built. Hit testing walks the Elements drawn, allocates nothing and runs
    /// no code of an Element.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public Element? HitTest(Point position)
    {
        VerifyUiThread();

        return Elements.TryHitTest(position, out var id) ? new Element(this, id) : null;
    }

    /// <summary>Sets whether an Element takes input.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="false"/> to let input through.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetHitTestable(ElementId id, bool value)
    {
        VerifyUiThread();

        Elements.SetHitTestable(id, value);
    }

    /// <summary>Attaches an Interceptor to an Element.</summary>
    /// <typeparam name="TInput">The case of Input Event.</typeparam>
    /// <param name="id">The Element.</param>
    /// <param name="interceptor">The Interceptor.</param>
    /// <param name="label">The name route records give the Interceptor, or <see langword="null"/> for the default.</param>
    /// <returns>The attachment, which ends when disposed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="interceptor"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal IDisposable AddInterceptor<TInput>(ElementId id, InputInterceptor<TInput> interceptor, string? label = null)
        where TInput : struct, IInputCase<TInput>
    {
        ArgumentNullException.ThrowIfNull(interceptor);

        VerifyUiThread();

        var entry = new InterceptorEntry<TInput>(this, id, interceptor, label);
        Elements.AddInterceptor(id, entry);
        ComponentSetup.Current?.Own(entry, entry);

        return entry;
    }

    /// <summary>Attaches a Behavior to an Element.</summary>
    /// <typeparam name="T">The type of the Behavior.</typeparam>
    /// <param name="id">The Element.</param>
    /// <param name="behavior">The Behavior.</param>
    /// <returns><paramref name="behavior"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="behavior"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Behavior is attached already, the Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal T AddBehavior<T>(ElementId id, T behavior)
        where T : Behavior
    {
        ArgumentNullException.ThrowIfNull(behavior);

        VerifyUiThread();
        if (behavior.IsAttached)
            throw new InvalidOperationException("The Behavior is attached to an Element already, and a Behavior belongs to one Element.");

        Elements.AddBehavior(id, behavior);
        var attachment = new BehaviorAttachment(this, id, behavior);
        ComponentSetup.Current?.Own(attachment, behavior);

        return behavior;
    }

    /// <summary>Detaches a Behavior from an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="behavior">The Behavior.</param>
    /// <returns><see langword="true"/> when the Behavior was attached to the Element.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="behavior"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal bool RemoveBehavior(ElementId id, Behavior behavior)
    {
        ArgumentNullException.ThrowIfNull(behavior);

        VerifyUiThread();

        return Elements.RemoveBehavior(id, behavior);
    }

    /// <summary>Sends an Input Event along its route: the Interceptors from the root down to the target, then the Behaviors from the target up to the root.</summary>
    /// <param name="input">The Input Event.</param>
    /// <param name="target">The Element the event is for.</param>
    /// <returns><see langword="true"/> when an Interceptor or a Behavior handled the event.</returns>
    /// <remarks>An exception that a handler throws ends the dispatch and reaches the caller, as for every callback of the UI thread.</remarks>
    private bool Dispatch(in InputEvent input, ElementId target)
    {
        var log = _recordingRoute;
        log?.Begin(input, target);

        var router = input.Kind == InputEventKind.Key ? _keyRouter : null;
        if (Elements.HandlerElementCount == 0 && router?.Set is null)
        {
            log?.End(false);

            return false;
        }

        var count = Elements.BuildRoute(target, ref _route);
        var route = _route;
        var context = new InputContext(this, target);

        for (var i = 0; i < count && !context.IsHandled; i++)
        {
            if (Elements.HandlersOf(route[i]) is not { } handlers)
                continue;

            context.Current = route[i];
            context.Phase = InputPhase.Intercept;
            foreach (var interceptor in handlers.Interceptors)
            {
                log?.Reached(route[i], InputPhase.Intercept, interceptor);
                interceptor.Invoke(input, ref context);
                if (context.IsHandled || !Elements.IsAlive(route[i]))
                    break;
            }
        }

        if (router?.Set is not null && !context.IsHandled && input.TryGetValue(out KeyInput key))
            router.Begin(key, route, count, ref context);

        for (var i = count - 1; i >= 0 && !context.IsHandled; i--)
        {
            if (Elements.HandlersOf(route[i]) is not { } handlers)
                continue;

            context.Current = route[i];
            context.Phase = i == count - 1 ? InputPhase.Target : InputPhase.Bubble;
            foreach (var behavior in handlers.Behaviors)
            {
                log?.Reached(route[i], context.Phase, behavior);
                behavior.Handle(input, ref context);
                if (context.IsHandled || !Elements.IsAlive(route[i]))
                    break;
            }
        }

        router?.End(ref context);

        log?.End(context.IsHandled);

        return context.IsHandled;
    }

    /// <summary>Handles an Input Event from the platform.</summary>
    /// <param name="input">The Input Event.</param>
    private void OnInput(in InputEvent input)
    {
        if (IsClosed)
            return;

        if (input.Kind == InputEventKind.Key)
        {
            CancelPointerOnEscape(input);
            OnKey(input);

            return;
        }

        if (input.TryGetValue(out WheelInput wheel))
        {
            OnWheel(input, wheel);

            return;
        }

        if (!input.TryGetValue(out PointerInput pointer))
            return;

        var hit = Elements.TryHitTest(pointer.Position, out var id);
        var isEnd = pointer.Kind is PointerEventKind.Leave or PointerEventKind.Cancel;
        if (pointer.Kind == PointerEventKind.Press)
            FocusForPress(hit, id);

        _pointerTarget = isEnd || !hit ? null : id;
        CaptureTargetFor(pointer, out var captured);
        TrackHover(pointer, hit && !isEnd ? id : null);

        var target = captured ?? (hit && !isEnd ? id : ElementId.Root);

        Dispatch(input, target);
        if (EndCaptureAfter(pointer))
            TrackHover(pointer, hit && !isEnd ? id : null);
    }
}
