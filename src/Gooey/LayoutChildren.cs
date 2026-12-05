namespace Gooey;

/// <summary>The children of the Element a layout is on, which the layout measures and arranges.</summary>
/// <remarks>
/// <para>
/// Children are reached by index, in tree order, so a layout can pass over them more than once and in any order, and
/// need not reach every one to know how many there are. It exists only while the layout runs. A virtualized list hands
/// out children the same way (ADR-0028).
/// </para>
/// </remarks>
public readonly ref struct LayoutChildren
{
    /// <summary>The store that holds the children.</summary>
    private readonly ElementStore _store;

    /// <summary>Where the indices of the children begin on the child stack of the store.</summary>
    private readonly int _first;

    /// <summary>Creates the view of the children one layout is given.</summary>
    /// <param name="store">The store.</param>
    /// <param name="first">Where the indices of the children begin on the child stack.</param>
    /// <param name="count">The number of children.</param>
    internal LayoutChildren(ElementStore store, int first, int count)
    {
        _store = store;
        _first = first;
        Count = count;
    }

    /// <summary>Gets the number of children.</summary>
    public int Count { get; }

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

            return new LayoutChild(_store, _store.StackedChild(_first + index));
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
