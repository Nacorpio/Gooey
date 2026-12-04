namespace Gooey;

/// <summary>What a Component builds with while it runs: it adds the Component's Elements and registers its cleanup.</summary>
/// <remarks>
/// <para>
/// A Component adds exactly one Element through its setup, with <see cref="AddBox"/>, <see cref="AddText"/> or
/// <see cref="Mount"/>, and puts everything else inside that Element. The setup can be used only while its Component runs.
/// </para>
/// <para>
/// A subscription to a Signal or a Signal Collection that is made while the Component runs ends when the Component is
/// unmounted. Until then, the Component keeps the target of the subscription alive. A service that subscribes for
/// itself must therefore not do so for the first time while a Component runs.
/// </para>
/// <para>
/// Unmounting a Component first ends its subscriptions, then runs its cleanup, last registered first.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// static Element Clock(ComponentSetup setup, TimeService time)
/// {
///     var box = setup.AddBox(new Rect(0f, 0f, 120f, 32f), Color.White);
///     var registration = time.Register(box);
///     setup.OnCleanup(registration.Dispose);
///
///     return box;
/// }
/// </code>
/// </example>
public sealed partial class ComponentSetup
{
    /// <summary>The setup of the Component running on this thread.</summary>
    [ThreadStatic]
    private static ComponentSetup? _current;

    /// <summary>The window the Component is mounted in.</summary>
    private readonly Window _window;

    /// <summary>The Element the Component is mounted in.</summary>
    private readonly ElementId _parent;

    /// <summary>The Elements added through the setup.</summary>
    private readonly List<ElementId> _added = [];

    /// <summary>The subscriptions made while the Component ran, and the targets they would otherwise hold only weakly.</summary>
    private List<(IDisposable Subscription, object Target)>? _subscriptions;

    /// <summary>The cleanup of the Component, in the order it was registered.</summary>
    private List<Action>? _cleanups;

    /// <summary>Whether the Component has returned or thrown.</summary>
    private bool _hasRun;

    /// <summary>Creates the setup of a Component that is about to run.</summary>
    /// <param name="window">The window the Component is mounted in.</param>
    /// <param name="parent">The Element the Component is mounted in.</param>
    internal ComponentSetup(Window window, ElementId parent)
    {
        _window = window;
        _parent = parent;
    }

    /// <summary>Gets or sets the setup of the Component running on this thread, if any.</summary>
    internal static ComponentSetup? Current
    {
        get => _current;
        set => _current = value;
    }

    /// <summary>Gets or sets the setup of the Component that wraps this one, when both returned the same Element.</summary>
    internal ComponentSetup? Outer { get; set; }

    /// <summary>Gets whether unmounting the Component has anything to do.</summary>
    internal bool NeedsCleanup => _subscriptions is not null || _cleanups is not null;

    /// <inheritdoc cref="Element.AddBox"/>
    /// <summary>Adds a Box where the Component is mounted.</summary>
    public Box AddBox(Rect bounds, Color fill, float cornerRadius = 0f)
    {
        VerifyRunning();

        var box = _window.AddBoxTo(_parent, bounds, fill, cornerRadius);
        Track(box);

        return box;
    }

    /// <inheritdoc cref="Element.AddText"/>
    /// <summary>Adds a Text where the Component is mounted.</summary>
    public Text AddText(Point origin, string content, Font font, Color color)
    {
        VerifyRunning();

        var text = _window.AddTextTo(_parent, origin, content, font, color);
        Track(text);

        return text;
    }

    /// <inheritdoc cref="Element.Mount"/>
    /// <summary>Mounts a child Component where this Component is mounted.</summary>
    public Element Mount<TProps>(Component<TProps> component, TProps props)
    {
        VerifyRunning();

        var element = _window.MountIn(_parent, component, props);
        Track(element);

        return element;
    }

    /// <summary>Registers work to run when the Component is unmounted.</summary>
    /// <param name="cleanup">The work. Its Elements still exist while it runs.</param>
    /// <exception cref="ArgumentNullException"><paramref name="cleanup"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Component has already run.</exception>
    public void OnCleanup(Action cleanup)
    {
        ArgumentNullException.ThrowIfNull(cleanup);

        VerifyRunning();
        (_cleanups ??= []).Add(cleanup);
    }

    /// <summary>Takes ownership of a subscription made while the Component runs.</summary>
    /// <param name="subscription">The subscription, which is disposed when the Component is unmounted.</param>
    /// <param name="target">The target of the subscription, which is kept alive until then.</param>
    internal void Own(IDisposable subscription, object target) => (_subscriptions ??= []).Add((subscription, target));

    /// <summary>Ends the setup once its Component has returned or thrown.</summary>
    internal void Finish() => _hasRun = true;

    /// <summary>Gets the ID of the Element the Component returned, which must be the one Element it added.</summary>
    /// <param name="root">The returned Element.</param>
    /// <returns>The ID.</returns>
    /// <exception cref="InvalidOperationException">The Component did not add exactly one Element, or returned another.</exception>
    internal ElementId VerifyRoot(Element root)
    {
        ElementId? only = null;
        var count = 0;
        foreach (var id in _added)
        {
            if (!_window.Elements.IsAlive(id))
                continue;

            only = id;
            count++;
        }

        if (count != 1 || root != new Element(_window, only!.Value))
            throw new InvalidOperationException("A Component must add exactly one Element through its setup, and return it.");

        return only.Value;
    }

    /// <summary>Removes what a Component that failed has built, and runs its cleanup.</summary>
    /// <param name="failures">Collects the exceptions the cleanup throws.</param>
    internal void Undo(ref List<Exception>? failures)
    {
        foreach (var id in _added)
        {
            if (!_window.Elements.IsAlive(id))
                continue;

            try
            {
                _window.RemoveElement(id);
            }
            catch (Exception exception)
            {
                (failures ??= []).Add(exception);
            }
        }

        CleanUp(ref failures);
    }

    /// <summary>Ends the subscriptions of the Component and runs its cleanup, last registered first.</summary>
    /// <param name="failures">Collects the exceptions the cleanup throws.</param>
    internal void CleanUp(ref List<Exception>? failures)
    {
        var subscriptions = _subscriptions;
        var cleanups = _cleanups;
        _subscriptions = null;
        _cleanups = null;

        if (subscriptions is not null)
        {
            foreach (var (subscription, _) in subscriptions)
                subscription.Dispose();
        }

        if (cleanups is null)
            return;

        var running = Current;
        Current = null;
        for (var i = cleanups.Count - 1; i >= 0; i--)
        {
            try
            {
                cleanups[i]();
            }
            catch (Exception exception)
            {
                (failures ??= []).Add(exception);
            }
        }

        Current = running;
    }

    /// <summary>Remembers an Element added through the setup.</summary>
    /// <param name="element">The Element.</param>
    private void Track(Element element) => _added.Add(element.Id);

    /// <summary>Throws unless the Component is still running.</summary>
    /// <exception cref="InvalidOperationException">The Component has already run.</exception>
    private void VerifyRunning()
    {
        if (_hasRun)
            throw new InvalidOperationException("A Component's setup can be used only while the Component runs.");
    }
}
