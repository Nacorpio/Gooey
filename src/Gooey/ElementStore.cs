using Gooey.Rendering;

namespace Gooey;

/// <summary>The Elements of one window, stored as structs in contiguous arrays and addressed by integer ID (ADR-0003).</summary>
/// <remarks>
/// <para>
/// Each column of Element data is its own array, indexed by Element ID, so a frame walks dense memory and allocates
/// nothing. The arrays double in size when they are full, which allocates only while Elements are added.
/// </para>
/// </remarks>
internal sealed class ElementStore
{
    /// <summary>The number of Elements the arrays hold before they first grow.</summary>
    private const int InitialCapacity = 16;

    /// <summary>The rectangle of each Element, in physical pixels.</summary>
    private Rect[] _bounds = new Rect[InitialCapacity];

    /// <summary>The fill color of each Element.</summary>
    private Color[] _fill = new Color[InitialCapacity];

    /// <summary>The corner radius of each Element, in physical pixels.</summary>
    private float[] _cornerRadius = new float[InitialCapacity];

    /// <summary>Gets the number of Elements.</summary>
    public int Count { get; private set; }

    /// <summary>Adds an Element.</summary>
    /// <param name="bounds">The rectangle, in physical pixels.</param>
    /// <param name="fill">The fill color.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels.</param>
    /// <returns>The ID of the new Element.</returns>
    public ElementId Add(Rect bounds, Color fill, float cornerRadius)
    {
        if (Count == _bounds.Length)
            Grow();

        var index = Count++;
        _bounds[index] = bounds;
        _fill[index] = fill;
        _cornerRadius[index] = cornerRadius;

        return new ElementId(index);
    }

    /// <summary>Gets a reference to the rectangle of an Element.</summary>
    /// <param name="id">The Element whose rectangle to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref Rect Bounds(ElementId id) => ref _bounds[id.Value];

    /// <summary>Gets a reference to the fill color of an Element.</summary>
    /// <param name="id">The Element whose fill to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref Color Fill(ElementId id) => ref _fill[id.Value];

    /// <summary>Gets a reference to the corner radius of an Element.</summary>
    /// <param name="id">The Element whose corner radius to get.</param>
    /// <returns>A reference into the store.</returns>
    public ref float CornerRadius(ElementId id) => ref _cornerRadius[id.Value];

    /// <summary>Writes the quad of every Element, in ID order, which is back to front.</summary>
    /// <param name="quads">The destination, at least <see cref="Count"/> long.</param>
    public void WriteQuads(Span<Quad> quads)
    {
        for (var i = 0; i < Count; i++)
            quads[i] = new Quad(_bounds[i], _fill[i], _cornerRadius[i]);
    }

    /// <summary>Doubles the capacity of every array.</summary>
    private void Grow()
    {
        var capacity = _bounds.Length * 2;
        Array.Resize(ref _bounds, capacity);
        Array.Resize(ref _fill, capacity);
        Array.Resize(ref _cornerRadius, capacity);
    }
}
