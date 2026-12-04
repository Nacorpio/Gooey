namespace Gooey.Rendering;

/// <summary>Keeps, for each buffer of a surface that draws into several in turn, what must be redrawn in it to show the latest frame.</summary>
/// <remarks>
/// <para>
/// A swap chain buffer still holds the frame that was last drawn into it, which is older than the frame before the one
/// being drawn. So each buffer must redraw the Damage of every packet since it was last drawn. A surface adds each
/// packet's Damage with <see cref="Add"/>, redraws <see cref="Pending"/> of the buffer it draws into, then calls
/// <see cref="MarkDrawn"/>.
/// </para>
/// <para>
/// Call <see cref="Reset"/> whenever the buffers hold nothing useful: when they are created, resized or lost.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// history.Add(packet.Damage.Span);
/// foreach (var region in history.Pending(index))
///     Redraw(index, region, packet);
/// history.MarkDrawn(index);
/// </code>
/// </example>
public sealed class DamageHistory
{
    /// <summary>What each buffer must redraw.</summary>
    private readonly DamageRegions[] _buffers;

    /// <summary>Creates a history for buffers of no size; give them one with <see cref="Reset"/>.</summary>
    /// <param name="bufferCount">The number of buffers.</param>
    /// <param name="strategy">How regions are merged, or <see langword="null"/> for <see cref="MergingDamageStrategy.Default"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="bufferCount"/> is less than <c>1</c>.</exception>
    public DamageHistory(int bufferCount, IDamageStrategy? strategy = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(bufferCount, 1);

        _buffers = new DamageRegions[bufferCount];
        for (var i = 0; i < bufferCount; i++)
            _buffers[i] = new DamageRegions(strategy);
    }

    /// <summary>Marks every buffer to be redrawn whole, at a size.</summary>
    /// <param name="size">The size of the buffers, in physical pixels.</param>
    public void Reset(PixelSize size)
    {
        foreach (var buffer in _buffers)
            buffer.Resize(size);
    }

    /// <summary>Adds the Damage of a new frame to every buffer.</summary>
    /// <param name="damage">The regions the frame changed.</param>
    public void Add(ReadOnlySpan<PixelRect> damage)
    {
        foreach (var buffer in _buffers)
            buffer.Add(damage);
    }

    /// <summary>Gets what a buffer must redraw.</summary>
    /// <param name="buffer">The index of the buffer.</param>
    /// <returns>Regions that do not overlap, valid until the history next changes.</returns>
    public ReadOnlySpan<PixelRect> Pending(int buffer) => _buffers[buffer].Regions;

    /// <summary>Records that a buffer was redrawn and shows the latest frame.</summary>
    /// <param name="buffer">The index of the buffer.</param>
    public void MarkDrawn(int buffer) => _buffers[buffer].Clear();
}
