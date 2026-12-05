namespace Gooey;

/// <summary>Numbers the layout properties of the process.</summary>
internal static class LayoutSlots
{
    /// <summary>The number of places taken.</summary>
    private static int _taken;

    /// <summary>Takes a place for a new layout property.</summary>
    /// <returns>The place, from <c>0</c>.</returns>
    public static int Take() => Interlocked.Increment(ref _taken) - 1;
}
