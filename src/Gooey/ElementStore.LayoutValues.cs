namespace Gooey;

/// <content>The values Elements set for the layout of their parent, one column for each property a window has seen.</content>
internal sealed partial class ElementStore
{
    /// <summary>The column of each layout property, at its slot, or <see langword="null"/> where no Element of the window set it.</summary>
    private LayoutColumn?[] _layoutValues = [];

    /// <summary>Gets the value an Element has of a layout property.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="id">The Element.</param>
    /// <param name="property">The property.</param>
    /// <returns>The value the Element set, or the default of the property.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public T LayoutValue<T>(ElementId id, LayoutProperty<T> property) => ValueAt(Index(id), property);

    /// <summary>Changes the value an Element has of a layout property.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="id">The Element.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when the value is new and a layout reads it, so the parent must be laid out again.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetLayoutValue<T>(ElementId id, LayoutProperty<T> property, T value)
    {
        var index = Index(id);
        if (EqualityComparer<T>.Default.Equals(ValueAt(index, property), value))
            return false;

        if (property.Slot >= _layoutValues.Length)
            Array.Resize(ref _layoutValues, property.Slot + 1);

        var column = (LayoutColumn<T>)(_layoutValues[property.Slot] ??= new LayoutColumn<T>(_kind.Length));
        column.Values[index] = value;
        column.IsSet[index] = true;

        var parent = _parent[index];
        if (_layout[parent] is null)
            return false;

        Record(index, InvalidationReason.LayoutChanged);
        InvalidateContent(parent);

        return true;
    }

    /// <summary>Gets the value the Element at an index has of a layout property.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="index">The index of an Element.</param>
    /// <param name="property">The property.</param>
    /// <returns>The value.</returns>
    internal T ValueAt<T>(int index, LayoutProperty<T> property)
    {
        var slot = property.Slot;

        return slot < _layoutValues.Length && _layoutValues[slot] is LayoutColumn<T> column && column.IsSet[index]
            ? column.Values[index]
            : property.DefaultValue;
    }

    /// <summary>Forgets the layout values of a removed Element.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearLayoutValues(int index)
    {
        foreach (var column in _layoutValues)
            column?.Clear(index);
    }

    /// <summary>Grows the columns of layout values.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowLayoutValues(int capacity)
    {
        foreach (var column in _layoutValues)
            column?.Grow(capacity);
    }

    /// <summary>The values of one layout property, whatever their type.</summary>
    private abstract class LayoutColumn
    {
        /// <summary>Forgets the value at an index.</summary>
        /// <param name="index">The index.</param>
        public abstract void Clear(int index);

        /// <summary>Makes room for more Elements.</summary>
        /// <param name="capacity">The new capacity.</param>
        public abstract void Grow(int capacity);
    }

    /// <summary>The values of one layout property.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="capacity">The number of Elements to make room for.</param>
    private sealed class LayoutColumn<T>(int capacity) : LayoutColumn
    {
        /// <summary>The value of each Element that set one.</summary>
        public T[] Values = new T[capacity];

        /// <summary>Whether each Element set a value.</summary>
        public bool[] IsSet = new bool[capacity];

        /// <inheritdoc/>
        public override void Clear(int index)
        {
            Values[index] = default!;
            IsSet[index] = false;
        }

        /// <inheritdoc/>
        public override void Grow(int capacity)
        {
            Array.Resize(ref Values, capacity);
            Array.Resize(ref IsSet, capacity);
        }
    }
}
