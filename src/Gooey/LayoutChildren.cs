namespace Gooey;

/// <summary>The children of the Element a layout is on, which the layout measures and arranges.</summary>
/// <remarks>
/// <para>
/// Children are reached by index, in tree order, so a layout can pass over them more than once and in any order, and
/// need not reach every one to know how many there are. It exists only while the layout runs.
/// </para>
/// <para>
/// On a virtualized Element (<see cref="IsVirtual"/>), <see cref="Count"/> is the number of items, and a child is built
/// the first time its index is read. A layout that reads only the items within <see cref="Viewport"/> builds only those,
/// and the framework lets go of the children a layout did not read when it has arranged them (ADR-0028).
/// </para>
/// </remarks>
public readonly ref struct LayoutChildren
{
    /// <summary>The store that holds the children.</summary>
    private readonly ElementStore _store;

    /// <summary>Where the indices of the children begin on the child stack of the store.</summary>
    private readonly int _first;

    /// <summary>Where the children come from when they are built on demand, or <see langword="null"/> when they all exist.</summary>
    private readonly IItemSource? _source;

    /// <summary>The index of the virtualized Element in the store.</summary>
    private readonly int _host;

    /// <summary>Creates the view of the children one layout is given.</summary>
    /// <param name="store">The store.</param>
    /// <param name="first">Where the indices of the children begin on the child stack.</param>
    /// <param name="count">The number of children.</param>
    /// <param name="source">Where the children are built on demand, or <see langword="null"/> when they all exist.</param>
    /// <param name="host">The index of the virtualized Element in the store.</param>
    internal LayoutChildren(ElementStore store, int first, int count, IItemSource? source = null, int host = 0)
    {
        _store = store;
        _first = first;
        Count = count;
        _source = source;
        _host = host;
    }

    /// <summary>Gets the number of children, or of items when <see cref="IsVirtual"/>.</summary>
    public int Count { get; }

    /// <summary>Gets whether a child is built when its index is first read, which only a layout that reads the items it needs keeps cheap.</summary>
    public bool IsVirtual => _source is not null;

    /// <summary>Gets the part of the Element that can be seen, measured from its top: the view of the nearest scrolling ancestor, or the client area of the window when there is none.</summary>
    /// <remarks><para>It follows <see cref="ScrollBy"/> at once.</para></remarks>
    public LayoutViewport Viewport => _store.ViewportOf(_host);

    /// <summary>Scrolls the nearest scrolling ancestor, so that what a layout above the view changed does not move what is in it.</summary>
    /// <param name="delta">The distance to scroll down, in physical pixels; negative scrolls up. The content size limits the offset when the Element is laid out.</param>
    /// <remarks>
    /// <para>
    /// A virtualizing layout that finds an item above the view larger than it estimated calls this with the difference,
    /// so the item at the top of the view stays at the same pixel. It does nothing when no ancestor scrolls.
    /// </para>
    /// </remarks>
    public void ScrollBy(float delta) => _store.ScrollAncestorBy(_host, delta);

    /// <summary>Gets a child.</summary>
    /// <param name="index">The position of the child among its siblings, from <c>0</c>.</param>
    /// <returns>The child.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is negative or not less than <see cref="Count"/>.</exception>
    public LayoutChild this[int index]
    {
        get
        {
            if ((uint)index >= (uint)Count)
                throw new ArgumentOutOfRangeException(nameof(index), index, "The layout has no child at this index.");

            return new LayoutChild(_store, _source is null ? _store.StackedChild(_first + index) : _store.RealizeItem(_source, _host, index));
        }
    }

    /// <summary>Gets an enumerator of the children, in tree order, which allocates nothing.</summary>
    /// <returns>The enumerator.</returns>
    public Enumerator GetEnumerator() => new(this);

    /// <summary>Walks the children of a layout.</summary>
    public ref struct Enumerator
    {
        /// <summary>The children.</summary>
        private readonly LayoutChildren _children;

        /// <summary>The index of the current child.</summary>
        private int _index;

        /// <summary>Creates an enumerator that stands before the first child.</summary>
        /// <param name="children">The children.</param>
        internal Enumerator(LayoutChildren children)
        {
            _children = children;
            _index = -1;
        }

        /// <summary>Gets the current child.</summary>
        public readonly LayoutChild Current => _children[_index];

        /// <summary>Moves to the next child.</summary>
        /// <returns><see langword="true"/> while there is one.</returns>
        public bool MoveNext() => ++_index < _children.Count;
    }
}
