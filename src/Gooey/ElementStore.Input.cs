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
    private void ClearInput(int index) => _passesInput[index] = false;

    /// <summary>Grows the columns of input.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowInput(int capacity)
    {
        Array.Resize(ref _passesInput, capacity);
        Array.Resize(ref _hitOrder, capacity);
        Array.Resize(ref _hitGeneration, capacity);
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
