namespace Gooey;

/// <summary>A rectangle of whole pixels, such as a region of a window that must be redrawn.</summary>
/// <param name="X">The column of the left edge, from the left of the client area.</param>
/// <param name="Y">The row of the top edge, from the top of the client area.</param>
/// <param name="Width">The number of columns.</param>
/// <param name="Height">The number of rows.</param>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    /// <summary>The largest distance from the origin a covering rectangle reaches, which keeps its edges and sizes within an <see cref="int"/>.</summary>
    private const float Limit = 1 << 24;

    /// <summary>Gets the column after the last column.</summary>
    public int Right => X + Width;

    /// <summary>Gets the row after the last row.</summary>
    public int Bottom => Y + Height;

    /// <summary>Gets whether the rectangle holds no pixel.</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>Gets the number of pixels.</summary>
    public long Area => IsEmpty ? 0 : (long)Width * Height;

    /// <summary>Gets the smallest rectangle of whole pixels that holds a rectangle and a margin around it.</summary>
    /// <param name="bounds">The rectangle, in physical pixels. Its width and height may be negative.</param>
    /// <param name="margin">The number of whole pixels added on every side.</param>
    /// <returns>The covering rectangle.</returns>
    public static PixelRect Covering(Rect bounds, int margin = 0)
    {
        var left = Edge(MathF.Floor(MathF.Min(bounds.X, bounds.X + bounds.Width)) - margin);
        var top = Edge(MathF.Floor(MathF.Min(bounds.Y, bounds.Y + bounds.Height)) - margin);
        var right = Edge(MathF.Ceiling(MathF.Max(bounds.X, bounds.X + bounds.Width)) + margin);
        var bottom = Edge(MathF.Ceiling(MathF.Max(bounds.Y, bounds.Y + bounds.Height)) + margin);

        return new PixelRect(left, top, right - left, bottom - top);
    }

    /// <summary>Gets whether two rectangles share a pixel.</summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns><see langword="true"/> when they share at least one pixel.</returns>
    public bool Intersects(PixelRect other) =>
        !IsEmpty && !other.IsEmpty && X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

    /// <summary>Gets whether every pixel of another rectangle is in this one.</summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns><see langword="true"/> when no pixel of <paramref name="other"/> is outside, as when it is empty.</returns>
    public bool Contains(PixelRect other) =>
        other.IsEmpty || (other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom);

    /// <summary>Gets the pixels two rectangles share.</summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns>The shared rectangle, or an empty one when they share no pixel.</returns>
    public PixelRect Intersect(PixelRect other)
    {
        if (!Intersects(other))
            return default;

        var left = Math.Max(X, other.X);
        var top = Math.Max(Y, other.Y);

        return new PixelRect(left, top, Math.Min(Right, other.Right) - left, Math.Min(Bottom, other.Bottom) - top);
    }

    /// <summary>Gets the smallest rectangle that holds two rectangles.</summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns>The union. An empty rectangle adds nothing to it.</returns>
    public PixelRect Union(PixelRect other)
    {
        if (other.IsEmpty)
            return this;

        if (IsEmpty)
            return other;

        var left = Math.Min(X, other.X);
        var top = Math.Min(Y, other.Y);

        return new PixelRect(left, top, Math.Max(Right, other.Right) - left, Math.Max(Bottom, other.Bottom) - top);
    }

    /// <summary>Converts a whole coordinate to an integer within <see cref="Limit"/>.</summary>
    /// <param name="value">The coordinate.</param>
    /// <returns>The coordinate, where not a number becomes <c>0</c>.</returns>
    private static int Edge(float value) => float.IsNaN(value) ? 0 : (int)Math.Clamp(value, -Limit, Limit);
}
