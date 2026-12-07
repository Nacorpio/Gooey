namespace Gooey;

/// <summary>A layout that stacks the items of a virtualized Element from top to bottom, and builds only the items in view and a margin around them.</summary>
/// <remarks>
/// <para>
/// Use it on the Element <see cref="Element.MountVirtual"/> returns, inside an Element whose <see cref="Element.Overflow"/>
/// is <see cref="Overflow.Scroll"/>. It is written on the layout protocol alone (ADR-0004), so an Extension can write
/// another virtualized layout in the same way.
/// </para>
/// <para>
/// An item has the height <see cref="EstimatedItemHeight"/> until it is built and measured. The list is as large as its
/// items are, with the estimate for those never built, so the scroll bar of the Element above can show the whole list.
/// When an item above the view turns out larger or smaller than the estimate, the layout scrolls by the difference, so the
/// item at the top of the view stays at the same pixel.
/// </para>
/// <para>
/// An item is as wide as the list. A layout keeps state about its items, so give each virtualized Element a layout of its own: one instance must not be shared between two lists.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var scroller = window.AddBox(new Rect(0f, 0f, 400f, 600f), Color.White);
/// scroller.Overflow = Overflow.Scroll;
/// var list = scroller.MountVirtual(messages, Row, new VirtualListLayout { EstimatedItemHeight = 48f });
/// </code>
/// </example>
public sealed class VirtualListLayout : IVirtualizingLayout
{
    /// <summary>The measured height of each item, or <see cref="float.NaN"/> for an item not measured yet.</summary>
    private float[] _measured = [];

    /// <summary>A Fenwick tree of how much each measured item differs from the estimate, with the sum of the first <c>i</c> items at <c>i</c>.</summary>
    private double[] _tree = [];

    /// <summary>The number of items the arrays are for.</summary>
    private int _count;

    /// <summary>How much the measured items differ from the estimate, summed over all items.</summary>
    private double _totalDelta;

    /// <summary>Whether <see cref="_tree"/> must be built again from <see cref="_measured"/>.</summary>
    private bool _isTreeStale;

    /// <summary>The item to scroll to at the next pass, or <c>-1</c> for none.</summary>
    private int _scrollTo = -1;

    /// <summary>Gets the height an item has until it is measured, in physical pixels, which is more than zero. The default is <c>32</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a finite number above zero.</exception>
    public float EstimatedItemHeight
    {
        get;
        init
        {
            if (!(value > 0f) || !float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value), value, "The estimated height must be a finite number above zero.");

            field = value;
        }
    } = 32f;

    /// <summary>Gets how far outside the view items are built too, above and below it, in physical pixels. The default is <c>64</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative or not a finite number.</exception>
    public float Overscan
    {
        get;
        init
        {
            if (!(value >= 0f) || !float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value), value, "The margin must be a finite number, zero or more.");

            field = value;
        }
    } = 64f;

    /// <summary>Scrolls a virtualized list so that an item is at the top of the view, as far as the content allows.</summary>
    /// <param name="list">The Element <see cref="Element.MountVirtual"/> returned, which has this layout.</param>
    /// <param name="index">The index of the item.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is negative.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    public void ScrollToItem(Element list, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        _scrollTo = index;
        list.InvalidateLayout();
    }

    /// <inheritdoc/>
    public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
    {
        Fit(children.Count);

        return new LayoutSize(float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : constraints.MinWidth, (float)Total);
    }

    /// <inheritdoc/>
    public void Arrange(LayoutChildren children, LayoutSize size)
    {
        Fit(children.Count);
        if (_count == 0)
            return;

        if (_scrollTo >= 0)
        {
            var target = Math.Min(_scrollTo, _count - 1);
            _scrollTo = -1;
            children.ScrollBy((float)Top(target) - children.Viewport.Start);
        }

        var view = children.Viewport;
        var start = Math.Max(0d, view.Start - Overscan);
        var end = view.End + Overscan;
        var first = ItemAt(start);

        // The item at the top of the view must stay at the same pixel when what is above it is measured.
        var anchor = ItemAt(Math.Max(0d, view.Start));
        var anchorTop = Top(anchor);
        var width = new LayoutConstraints(size.Width, size.Width, 0f, float.PositiveInfinity);
        for (var i = first; i < _count && Top(i) <= end; i++)
            Record(i, children[i].Measure(width).Height);

        var shift = Top(anchor) - anchorTop;
        if (shift != 0d)
            children.ScrollBy((float)shift);

        for (var i = first; i < _count && Top(i) <= end; i++)
            children[i].Arrange(new LayoutRect(0f, (float)Top(i), size.Width, Height(i)));
    }

    /// <inheritdoc/>
    public void ItemsChanged(CollectionChangeKind kind, int index, int oldIndex)
    {
        // Edits that came before the layout first ran, or that this layout did not see one by one, leave nothing to move.
        var fits = kind switch
        {
            CollectionChangeKind.Insert => index >= 0 && index <= _count,
            CollectionChangeKind.Remove => index >= 0 && index < _count,
            CollectionChangeKind.Move => index >= 0 && index < _count && oldIndex >= 0 && oldIndex < _count,
            _ => index >= 0 && index < _count,
        };
        if (!fits)
        {
            Array.Fill(_measured, float.NaN);
            _isTreeStale = true;

            return;
        }

        switch (kind)
        {
            case CollectionChangeKind.Insert:
                Resize(_count + 1);
                Array.Copy(_measured, index, _measured, index + 1, _count - 1 - index);
                _measured[index] = float.NaN;
                break;
            case CollectionChangeKind.Remove:
                Array.Copy(_measured, index + 1, _measured, index, _count - 1 - index);
                Resize(_count - 1);
                break;
            case CollectionChangeKind.Move:
                var height = _measured[oldIndex];
                if (oldIndex < index)
                    Array.Copy(_measured, oldIndex + 1, _measured, oldIndex, index - oldIndex);
                else
                    Array.Copy(_measured, index, _measured, index + 1, oldIndex - index);

                _measured[index] = height;
                break;
            default:
                _measured[index] = float.NaN;
                break;
        }

        _isTreeStale = true;
    }

    /// <summary>Gets the height of all items together.</summary>
    private double Total => (_count * (double)EstimatedItemHeight) + Delta();

    /// <summary>Gets how much the measured items differ from the estimate, summed over all items.</summary>
    /// <returns>The sum.</returns>
    private double Delta()
    {
        Rebuild();

        return _totalDelta;
    }

    /// <summary>Gets the height of an item.</summary>
    /// <param name="index">The index of the item.</param>
    /// <returns>Its measured height, or the estimate if it was never measured.</returns>
    private float Height(int index) => float.IsNaN(_measured[index]) ? EstimatedItemHeight : _measured[index];

    /// <summary>Gets where an item starts, measured from the top of the list.</summary>
    /// <param name="index">The index of the item, or the number of items for the end of the list.</param>
    /// <returns>The distance, in physical pixels.</returns>
    private double Top(int index)
    {
        Rebuild();
        var sum = 0d;
        for (var i = index; i > 0; i -= i & -i)
            sum += _tree[i];

        return (index * (double)EstimatedItemHeight) + sum;
    }

    /// <summary>Gets the item that covers a distance from the top of the list.</summary>
    /// <param name="y">The distance, in physical pixels.</param>
    /// <returns>The last item that starts at or above <paramref name="y"/>.</returns>
    private int ItemAt(double y)
    {
        var low = 0;
        var high = _count - 1;
        while (low < high)
        {
            var middle = low + ((high - low + 1) / 2);
            if (Top(middle) <= y)
                low = middle;
            else
                high = middle - 1;
        }

        return low;
    }

    /// <summary>Keeps the height an item was measured at.</summary>
    /// <param name="index">The index of the item.</param>
    /// <param name="height">The height, in physical pixels.</param>
    private void Record(int index, float height)
    {
        var change = height - (double)Height(index);
        if (change == 0d && !float.IsNaN(_measured[index]))
            return;

        _measured[index] = height;
        if (_isTreeStale)
            return;

        _totalDelta += change;
        for (var i = index + 1; i <= _count; i += i & -i)
            _tree[i] += change;
    }

    /// <summary>Makes the arrays fit the number of items the list holds.</summary>
    /// <param name="count">The number of items.</param>
    private void Fit(int count)
    {
        if (count == _count)
            return;

        var old = _count;
        Resize(count);
        if (count > old)
            Array.Fill(_measured, float.NaN, old, count - old);

        _isTreeStale = true;
    }

    /// <summary>Changes the number of items the arrays are for.</summary>
    /// <param name="count">The number of items.</param>
    private void Resize(int count)
    {
        if (_measured.Length < count)
            Array.Resize(ref _measured, Math.Max(count, _measured.Length * 2));

        if (_tree.Length < count + 1)
            Array.Resize(ref _tree, Math.Max(count + 1, _tree.Length * 2));

        _count = count;
    }

    /// <summary>Builds the tree again from what was measured, if an edit made it stale.</summary>
    private void Rebuild()
    {
        if (!_isTreeStale)
            return;

        _isTreeStale = false;
        Array.Clear(_tree, 0, _count + 1);
        _totalDelta = 0d;
        for (var i = 1; i <= _count; i++)
        {
            var change = float.IsNaN(_measured[i - 1]) ? 0d : _measured[i - 1] - (double)EstimatedItemHeight;
            _totalDelta += change;
            _tree[i] += change;
            var parent = i + (i & -i);
            if (parent <= _count)
                _tree[parent] += _tree[i];
        }
    }
}
