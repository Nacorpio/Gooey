using Gooey.Input;

namespace Gooey;

internal sealed partial class ElementStore
{
    /// <summary>Whether an Element lets input through to what is below it; <see langword="false"/> is the default, so a new Element takes input.</summary>
    private bool[] _passesInput = new bool[InitialCapacity];

    /// <summary>The Elements of the last draw list, in the order they were drawn, as indexes.</summary>
    private int[] _hitOrder = new int[InitialCapacity];

    /// <summary>The generation each Element of <see cref="_hitOrder"/> had when it was drawn.</summary>
    private int[] _hitGeneration = new int[InitialCapacity];

    /// <summary>The number of Elements in <see cref="_hitOrder"/>.</summary>
    private int _hitCount;

    /// <summary>The Interceptors and Behaviors of each Element, or <see langword="null"/> for an Element that has none.</summary>
    private InputHandlers?[] _handlers = new InputHandlers?[InitialCapacity];

    /// <summary>Gets the number of Elements that have an Interceptor or a Behavior, so dispatching can skip building a route when there are none.</summary>
    public int HandlerElementCount { get; private set; }

    /// <summary>Gets the Interceptors and Behaviors of an Element.</summary>
    /// <param name="id">The Element, which may have been removed meanwhile.</param>
    /// <returns>The handlers, or <see langword="null"/> when the Element has none or no longer exists.</returns>
    public InputHandlers? HandlersOf(ElementId id) => _generation[id.Index] == id.Generation ? _handlers[id.Index] : null;

    /// <summary>Writes the route from the root to an Element into a buffer.</summary>
    /// <param name="target">The Element, where the route ends.</param>
    /// <param name="route">The buffer, which is replaced by a longer one when the route does not fit.</param>
    /// <returns>The number of Elements on the route, from the root, which is first, to <paramref name="target"/>.</returns>
    public int BuildRoute(ElementId target, ref ElementId[] route)
    {
        var depth = 1;
        for (var i = Index(target); i != None; i = _parent[i])
            depth++;

        if (route.Length < depth)
            route = new ElementId[Math.Max(depth, route.Length * 2)];

        var at = depth - 1;
        for (var i = Index(target); i != None; i = _parent[i])
            route[at--] = new ElementId(i, _generation[i]);

        route[0] = ElementId.Root;

        return depth;
    }

    /// <summary>Adds an Interceptor to an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="interceptor">The Interceptor, which runs after those added before it.</param>
    public void AddInterceptor(ElementId id, InterceptorEntry interceptor)
    {
        var index = Index(id);
        var handlers = _handlers[index];
        if (handlers is null)
            HandlerElementCount++;

        _handlers[index] = (handlers ?? InputHandlers.Empty).WithInterceptor(interceptor);
    }

    /// <summary>Removes an Interceptor from an Element.</summary>
    /// <param name="id">The Element, which may have been removed.</param>
    /// <param name="interceptor">The Interceptor.</param>
    public void RemoveInterceptor(ElementId id, InterceptorEntry interceptor)
    {
        if (!IsAlive(id) || _handlers[id.Index] is not { } handlers)
            return;

        SetHandlers(id.Index, handlers.WithoutInterceptor(interceptor));
    }

    /// <summary>Adds a Behavior to an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="behavior">The Behavior, which runs after those added before it.</param>
    public void AddBehavior(ElementId id, Behavior behavior)
    {
        var index = Index(id);
        var handlers = _handlers[index];
        if (handlers is null)
            HandlerElementCount++;

        _handlers[index] = (handlers ?? InputHandlers.Empty).WithBehavior(behavior);
        behavior.Attach(id);
    }

    /// <summary>Removes a Behavior from an Element.</summary>
    /// <param name="id">The Element, which may have been removed.</param>
    /// <param name="behavior">The Behavior.</param>
    /// <returns><see langword="true"/> when the Behavior was attached to the Element.</returns>
    public bool RemoveBehavior(ElementId id, Behavior behavior)
    {
        if (!IsAlive(id) || _handlers[id.Index] is not { } handlers || !handlers.HasBehavior(behavior))
            return false;

        SetHandlers(id.Index, handlers.WithoutBehavior(behavior));
        behavior.Detach();

        return true;
    }

    /// <summary>Stores the handlers of an Element, and forgets the entry when none are left.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="handlers">The handlers.</param>
    private void SetHandlers(int index, InputHandlers handlers)
    {
        if (handlers.IsEmpty)
        {
            _handlers[index] = null;
            HandlerElementCount--;
        }
        else
        {
            _handlers[index] = handlers;
        }
    }

    /// <summary>Gets whether an Element takes input.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when pointer input can hit the Element.</returns>
    public bool IsHitTestable(ElementId id) => !_passesInput[Index(id)];

    /// <summary>Sets whether an Element takes input.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="false"/> to let pointer input through to what is below the Element.</param>
    public void SetHitTestable(ElementId id, bool value) => _passesInput[Index(id)] = !value;

    /// <summary>Finds the topmost Element that takes input at a point, among those the last draw list drew.</summary>
    /// <param name="point">The point, in physical pixels from the top-left corner of the client area.</param>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when an Element was hit.</returns>
    public bool TryHitTest(Point point, out ElementId id)
    {
        for (var k = _hitCount - 1; k >= 0; k--)
        {
            var i = _hitOrder[k];
            if (_generation[i] != _hitGeneration[k] || _passesInput[i])
                continue;

            if (Contains(WindowBounds(i), _kind[i] == ElementKind.Box ? _cornerRadius[i] : 0f, point))
            {
                id = new ElementId(i, _generation[i]);

                return true;
            }
        }

        id = default;

        return false;
    }

    /// <summary>Forgets the draw order, before a draw list is written.</summary>
    private void BeginHitOrder() => _hitCount = 0;

    /// <summary>Notes that an Element was drawn next, so it is above the Elements drawn before it.</summary>
    /// <param name="index">The index of the Element.</param>
    private void RecordHit(int index)
    {
        _hitOrder[_hitCount] = index;
        _hitGeneration[_hitCount++] = _generation[index];
    }

    /// <summary>Makes a removed Element take input again, so what reuses its index starts as every Element does.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearInput(int index)
    {
        _passesInput[index] = false;
        if (_handlers[index] is not { } handlers)
            return;

        _handlers[index] = null;
        HandlerElementCount--;
        foreach (var behavior in handlers.Behaviors)
            behavior.Detach();
    }

    /// <summary>Grows the columns of input.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowInput(int capacity)
    {
        Array.Resize(ref _passesInput, capacity);
        Array.Resize(ref _hitOrder, capacity);
        Array.Resize(ref _hitGeneration, capacity);
        Array.Resize(ref _handlers, capacity);
    }

    /// <summary>Tests a point against a rectangle with rounded corners.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="radius">The corner radius, which is limited to half the shorter side.</param>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true"/> when the point is inside the shape, including its edge on the top and left.</returns>
    private static bool Contains(Rect rect, float radius, Point point)
    {
        if (!(rect.Width > 0f) || !(rect.Height > 0f))
            return false;

        var x = point.X - rect.X;
        var y = point.Y - rect.Y;
        if (x < 0f || y < 0f || x >= rect.Width || y >= rect.Height)
            return false;

        radius = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
        if (radius <= 0f)
            return true;

        // Only the four corner squares can be outside the shape; there the point must be within the radius of the corner's center.
        var dx = x < radius ? radius - x : x > rect.Width - radius ? x - (rect.Width - radius) : 0f;
        var dy = y < radius ? radius - y : y > rect.Height - radius ? y - (rect.Height - radius) : 0f;

        return (dx * dx) + (dy * dy) <= radius * radius;
    }
}
