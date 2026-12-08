using Gooey.Input;

namespace Gooey;

/// <content>
/// The Tab order, focus scopes and scrolling the focused Element into view.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The value that ends a walk over Elements.</summary>
    public const int End = -1;

    /// <summary>The place of each Element in the Tab order; <c>0</c> is the default, which keeps tree order.</summary>
    private int[] _focusOrder = new int[InitialCapacity];

    /// <summary>The kind of focus scope each Element is.</summary>
    private FocusScopeKind[] _scope = new FocusScopeKind[InitialCapacity];

    /// <summary>Whether each Element takes text, so its focus ring shows after a pointer press too.</summary>
    private bool[] _acceptsText = new bool[InitialCapacity];

    /// <summary>Whether each Element asks for focus when it can take it.</summary>
    private bool[] _focusOnMount = new bool[InitialCapacity];

    /// <summary>The Element each focus scope of kind trap returns focus to when it ends.</summary>
    private ElementId[] _trapRestore = new ElementId[InitialCapacity];

    /// <summary>Whether each focus scope of kind trap has an Element to return focus to.</summary>
    private bool[] _hasTrapRestore = new bool[InitialCapacity];

    /// <summary>The Element of each focus scope of kind group that had focus last, which the Tab order enters it at.</summary>
    private ElementId[] _groupLast = new ElementId[InitialCapacity];

    /// <summary>Gets whether a trap that was removed with the Element that had focus left an Element to return focus to, until the window has done so.</summary>
    public bool HasPendingRestore { get; private set; }

    /// <summary>Gets the Element that focus returns to, when <see cref="HasPendingRestore"/> is <see langword="true"/>.</summary>
    public ElementId PendingRestore { get; private set; }

    /// <summary>Gets the place of an Element in the Tab order.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The place; Elements with a lower place come first, and those with the same place keep tree order.</returns>
    public int GetFocusOrder(ElementId id) => _focusOrder[Index(id)];

    /// <summary>Sets the place of an Element in the Tab order.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="order">The place.</param>
    public void SetFocusOrder(ElementId id, int order) => _focusOrder[Index(id)] = order;

    /// <summary>Gets the kind of focus scope an Element is.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The kind.</returns>
    public FocusScopeKind GetFocusScope(ElementId id) => _scope[Index(id)];

    /// <summary>Sets the kind of focus scope an Element is.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="kind">The kind.</param>
    public void SetFocusScope(ElementId id, FocusScopeKind kind)
    {
        var index = Index(id);
        _scope[index] = kind;
        _hasTrapRestore[index] = false;
        _trapRestore[index] = default;
        _groupLast[index] = default;
    }

    /// <summary>Remembers the Element a trap returns focus to when it ends.</summary>
    /// <param name="id">The Element that is the trap.</param>
    /// <param name="hasRestore">Whether there is an Element to return to.</param>
    /// <param name="restore">The Element to return to.</param>
    public void SetTrapRestore(ElementId id, bool hasRestore, ElementId restore)
    {
        var index = Index(id);
        _hasTrapRestore[index] = hasRestore;
        _trapRestore[index] = hasRestore ? restore : default;
    }

    /// <summary>Gets the Element a trap returns focus to when it ends.</summary>
    /// <param name="id">The Element that is the trap.</param>
    /// <param name="restore">The Element to return to.</param>
    /// <returns><see langword="true"/> when there is one.</returns>
    public bool TryGetTrapRestore(ElementId id, out ElementId restore)
    {
        var index = Index(id);
        restore = _trapRestore[index];

        return _hasTrapRestore[index];
    }

    /// <summary>Gets whether an Element takes text.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when its focus ring shows after a pointer press too.</returns>
    public bool AcceptsText(ElementId id) => _acceptsText[Index(id)];

    /// <summary>Sets whether an Element takes text.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="true"/> when its focus ring shows after a pointer press too.</param>
    public void SetAcceptsText(ElementId id, bool value) => _acceptsText[Index(id)] = value;

    /// <summary>Gets whether an Element asks for focus when it can take it.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool GetFocusOnMount(ElementId id) => _focusOnMount[Index(id)];

    /// <summary>Sets whether an Element asks for focus when it can take it.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="true"/> to ask.</param>
    public void SetFocusOnMount(ElementId id, bool value) => _focusOnMount[Index(id)] = value;

    /// <summary>Gets the ID of the Element at an index.</summary>
    /// <param name="index">The index of an Element that is in the tree.</param>
    /// <returns>The ID.</returns>
    public ElementId IdAt(int index) => new(index, _generation[index]);

    /// <summary>Gets the nearest focus scope of a kind that holds an Element, the Element itself included.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="kind">The kind to look for.</param>
    /// <param name="scope">The scope.</param>
    /// <returns><see langword="true"/> when there is one.</returns>
    public bool TryFindScope(ElementId id, FocusScopeKind kind, out ElementId scope)
    {
        scope = default;
        if (!IsAlive(id))
            return false;

        for (var i = id.Index; i != None; i = _parent[i])
        {
            if (_scope[i] == kind)
            {
                scope = IdAt(i);

                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the Element Tab or Shift+Tab moves focus to.</summary>
    /// <param name="current">The Element that has focus, or <see langword="default"/> when <paramref name="hasCurrent"/> is <see langword="false"/>.</param>
    /// <param name="hasCurrent">Whether an Element has focus.</param>
    /// <param name="direction">The direction: <see cref="FocusDirection.Next"/> or <see cref="FocusDirection.Previous"/>, or <see cref="FocusDirection.First"/> or <see cref="FocusDirection.Last"/> for the ends of the order.</param>
    /// <param name="target">The Element to focus.</param>
    /// <returns><see langword="true"/> when there is a stop to move to.</returns>
    /// <remarks>
    /// <para>
    /// The stops are the focusable Elements that are enabled and not hidden, in the order of <see cref="GetFocusOrder"/> and then tree order. A focus scope
    /// of kind group is one stop, entered at the Element of it that had focus last. When the focused Element is inside a trap, only the Elements of
    /// the trap are stops. The order wraps. It walks the tree twice and allocates nothing.
    /// </para>
    /// </remarks>
    public bool TryFindTabStop(ElementId current, bool hasCurrent, FocusDirection direction, out ElementId target)
    {
        target = default;
        var root = None;
        if (hasCurrent && IsAlive(current) && TryFindScope(current, FocusScopeKind.Trap, out var trap))
            root = trap.Index;

        if (!IsReachable(root))
            return false;

        var focus = hasCurrent && IsAlive(current) ? current.Index : End;
        var hasKey = false;
        var currentOrder = 0;
        var currentPosition = 0;
        if (focus != End && direction is FocusDirection.Next or FocusDirection.Previous)
        {
            var position = 0;
            for (var node = root; node != End;)
            {
                var stop = StopOf(node, root, out var descend);
                if (stop != End && (stop == focus || (_scope[node] == FocusScopeKind.Group && node != root && IsSelfOrBelow(IdAt(node), current))))
                {
                    (hasKey, currentOrder, currentPosition) = (true, _focusOrder[node], position);
                    break;
                }

                position++;
                node = NextInSubtree(node, root, descend);
            }
        }

        var forward = direction is FocusDirection.Next or FocusDirection.First;
        var wantsEnd = !hasKey || direction is FocusDirection.First or FocusDirection.Last;
        var best = End;
        for (var attempt = 0; attempt < 2 && best == End; attempt++)
        {
            // Past the last stop the order wraps to the first, and before the first to the last.
            wantsEnd |= attempt == 1;
            var bestOrder = 0;
            var bestPosition = 0;
            var scanned = 0;
            for (var node = root; node != End;)
            {
                var stop = StopOf(node, root, out var descend);
                if (stop != End)
                {
                    var order = _focusOrder[node];
                    var after = order > currentOrder || (order == currentOrder && scanned > currentPosition);
                    var before = order < currentOrder || (order == currentOrder && scanned < currentPosition);
                    var isCandidate = wantsEnd || (forward ? after : before);
                    if (isCandidate && (best == End || (forward ? IsBefore(order, scanned, bestOrder, bestPosition) : IsBefore(bestOrder, bestPosition, order, scanned))))
                        (best, bestOrder, bestPosition) = (stop, order, scanned);
                }

                scanned++;
                node = NextInSubtree(node, root, descend);
            }
        }

        if (best == End)
            return false;

        target = IdAt(best);

        return true;
    }

    /// <summary>Finds the Element an arrow key moves focus to inside the focus scope of kind group that holds the focused Element.</summary>
    /// <param name="current">The Element that has focus.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="target">The Element to focus.</param>
    /// <returns><see langword="true"/> when there is a group and a stop in that direction. Focus does not wrap around the group.</returns>
    public bool TryFindGroupStop(ElementId current, FocusDirection direction, out ElementId target)
    {
        target = default;
        if (!IsAlive(current) || current.Index == None || !TryFindScope(IdAt(_parent[current.Index]), FocusScopeKind.Group, out var group))
            return false;

        var previous = End;
        var first = End;
        var last = End;
        var next = End;
        var seen = false;
        var root = group.Index;
        for (var node = root; node != End; node = NextInSubtree(node, root, true))
        {
            if (!_focusable[node] || !IsReachable(node))
                continue;

            if (first == End)
                first = node;

            last = node;
            if (node == current.Index)
                seen = true;
            else if (!seen)
                previous = node;
            else if (next == End)
                next = node;
        }

        var found = direction switch
        {
            FocusDirection.Next => next,
            FocusDirection.Previous => previous,
            FocusDirection.First => first,
            _ => last,
        };
        if (found == End || found == current.Index)
            return false;

        target = IdAt(found);

        return true;
    }

    /// <summary>Finds the first Element inside another that can take focus, for a trap to move focus into when it starts.</summary>
    /// <param name="scope">The Element.</param>
    /// <param name="target">The Element to focus.</param>
    /// <returns><see langword="true"/> when there is one.</returns>
    public bool TryFindFirstStop(ElementId scope, out ElementId target)
    {
        target = default;
        var root = Index(scope);
        if (!IsReachable(root))
            return false;

        for (var node = root; node != End; node = NextInSubtree(node, root, true))
        {
            if (!_focusable[node])
                continue;

            target = IdAt(node);

            return true;
        }

        return false;
    }

    /// <summary>Takes the Element that focus returns to after a trap was removed along with the focused Element.</summary>
    /// <param name="restore">The Element.</param>
    /// <returns><see langword="true"/> when there is one.</returns>
    public bool TakePendingRestore(out ElementId restore)
    {
        restore = PendingRestore;
        var had = HasPendingRestore;
        HasPendingRestore = false;
        PendingRestore = default;

        return had;
    }

    /// <summary>Gets the Element that follows another in the subtree of an Element, in tree order, for a walk that sees every Element and so also the disabled ones.</summary>
    /// <param name="node">The Element whose next to get, or <see cref="End"/> to start.</param>
    /// <param name="root">The index of the Element whose subtree is walked.</param>
    /// <returns>The index, or <see cref="End"/> after the last Element.</returns>
    public int NextOfSubtree(int node, int root)
    {
        if (node == End)
            return root;

        if (_firstChild[node] != None)
            return _firstChild[node];

        while (node != root)
        {
            if (_nextSibling[node] != None)
                return _nextSibling[node];

            node = _parent[node];
        }

        return End;
    }

    /// <summary>Scrolls the scrolling Elements above an Element so that the Element is inside their view, or as much of it as fits.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when something scrolled.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool ScrollIntoView(ElementId id)
    {
        var index = Index(id);
        var moved = false;
        for (var scroller = _parent[index]; ; scroller = _parent[scroller])
        {
            if (_overflow[scroller] == Overflow.Scroll && scroller != None)
            {
                var element = WindowPosition(id);
                var view = WindowPosition(IdAt(scroller));
                var size = _bounds[index];
                var port = _bounds[scroller];
                var mirror = _layout[scroller] is not null && _isMirrored[scroller] ? -1f : 1f;
                var dx = Overhang(element.X, size.Width, view.X, port.Width);
                var dy = Overhang(element.Y, size.Height, view.Y, port.Height);
                if ((dx != 0f || dy != 0f) && TryScrollBy(IdAt(scroller), new Point(dx * mirror, dy)))
                    moved = true;
            }

            if (scroller == None)
                return moved;
        }
    }

    /// <summary>Gets how far to scroll to bring a span into the view along one axis.</summary>
    /// <param name="start">Where the span starts.</param>
    /// <param name="length">The length of the span.</param>
    /// <param name="viewStart">Where the view starts.</param>
    /// <param name="viewLength">The length of the view.</param>
    /// <returns>The distance, which is negative to scroll toward the start; a span longer than the view is aligned at its start.</returns>
    private static float Overhang(float start, float length, float viewStart, float viewLength)
    {
        if (start < viewStart || length > viewLength)
            return start - viewStart;

        var overshoot = start + length - (viewStart + viewLength);

        return overshoot > 0f ? overshoot : 0f;
    }

    /// <summary>Gets whether one place in the Tab order comes before another.</summary>
    /// <param name="order">The order of the first.</param>
    /// <param name="position">The tree position of the first.</param>
    /// <param name="otherOrder">The order of the second.</param>
    /// <param name="otherPosition">The tree position of the second.</param>
    /// <returns><see langword="true"/> when the first comes first.</returns>
    private static bool IsBefore(int order, int position, int otherOrder, int otherPosition) => order < otherOrder || (order == otherOrder && position < otherPosition);

    /// <summary>Gets the stop an Element stands for in the Tab order.</summary>
    /// <param name="node">The index of the Element.</param>
    /// <param name="root">The index of the Element the walk started at, which is never made a group.</param>
    /// <param name="descend">Whether the Elements inside it can be stops of their own.</param>
    /// <returns>The Element to focus, or <see cref="End"/> when the Element is not a stop.</returns>
    private int StopOf(int node, int root, out bool descend)
    {
        if (_scope[node] == FocusScopeKind.Group && node != root)
        {
            descend = false;

            return GroupEntry(node);
        }

        descend = true;

        return _focusable[node] ? node : End;
    }

    /// <summary>Gets the Element the Tab order enters a focus scope of kind group at.</summary>
    /// <param name="group">The index of the scope.</param>
    /// <returns>The Element of it that had focus last, when it can still take focus, and else the first that can; or <see cref="End"/> when none can.</returns>
    private int GroupEntry(int group)
    {
        var last = _groupLast[group];
        if (last.Index != None && IsAlive(last) && _focusable[last.Index] && IsReachable(last.Index) && IsSelfOrBelow(IdAt(group), last))
            return last.Index;

        for (var node = group; node != End; node = NextInSubtree(node, group, true))
        {
            if (_focusable[node] && node != None)
                return node;
        }

        return End;
    }

    /// <summary>Gets whether an Element and all its ancestors are enabled and shown.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <returns><see langword="true"/> when none is disabled, or hidden by a virtualized parent.</returns>
    private bool IsReachable(int index)
    {
        for (var i = index; i != None; i = _parent[i])
        {
            if (_disabled[i] || _hidden[i])
                return false;
        }

        return true;
    }

    /// <summary>Gets the Element that follows another in the subtree of an Element, skipping what is disabled or hidden.</summary>
    /// <param name="node">The index of the Element the walk is at.</param>
    /// <param name="root">The index of the Element whose subtree is walked.</param>
    /// <param name="descend">Whether to enter the children of <paramref name="node"/>.</param>
    /// <returns>The index, or <see cref="End"/> after the last Element.</returns>
    private int NextInSubtree(int node, int root, bool descend)
    {
        if (descend)
        {
            for (var child = _firstChild[node]; child != None; child = _nextSibling[child])
            {
                if (!_hidden[child] && !_disabled[child])
                    return child;
            }
        }

        while (node != root)
        {
            for (var sibling = _nextSibling[node]; sibling != None; sibling = _nextSibling[sibling])
            {
                if (!_hidden[sibling] && !_disabled[sibling])
                    return sibling;
            }

            node = _parent[node];
        }

        return End;
    }

    /// <summary>Remembers, for the focus scopes of kind group above an Element, that it had focus last.</summary>
    /// <param name="id">The Element that gained focus.</param>
    private void NoteGroupFocus(ElementId id)
    {
        for (var i = _parent[id.Index]; i != None; i = _parent[i])
        {
            if (_scope[i] == FocusScopeKind.Group)
                _groupLast[i] = id;
        }
    }

    /// <summary>Clears what an Element that is being removed held for the Tab order, and notes where focus returns when a trap goes with the focused Element.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearFocusNavigation(int index)
    {
        // A trap is freed after what is inside it, so the focused Element is the removed one when it was inside.
        if (_scope[index] == FocusScopeKind.Trap && _hasTrapRestore[index] && IsFocusRemovalPending && IsSelfOrBelowRemoved(index, FocusRemoved))
            (HasPendingRestore, PendingRestore) = (true, _trapRestore[index]);

        _focusOrder[index] = 0;
        _scope[index] = FocusScopeKind.None;
        _acceptsText[index] = false;
        _focusOnMount[index] = false;
        _trapRestore[index] = default;
        _hasTrapRestore[index] = false;
        _groupLast[index] = default;
    }

    /// <summary>Gets whether an Element that was removed lay at or below another, going by the parent links that removal leaves.</summary>
    /// <param name="ancestor">The index of the Element that may be above.</param>
    /// <param name="removed">The Element that was removed.</param>
    /// <returns><see langword="true"/> when it was inside.</returns>
    private bool IsSelfOrBelowRemoved(int ancestor, ElementId removed)
    {
        for (var i = removed.Index; i != None; i = _parent[i])
        {
            if (i == ancestor)
                return true;
        }

        return false;
    }

    /// <summary>Grows the columns of the Tab order.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowFocusNavigation(int capacity)
    {
        Array.Resize(ref _focusOrder, capacity);
        Array.Resize(ref _scope, capacity);
        Array.Resize(ref _acceptsText, capacity);
        Array.Resize(ref _focusOnMount, capacity);
        Array.Resize(ref _trapRestore, capacity);
        Array.Resize(ref _hasTrapRestore, capacity);
        Array.Resize(ref _groupLast, capacity);
    }
}
