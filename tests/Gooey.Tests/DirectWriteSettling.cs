using System.Diagnostics;
using Gooey.Rendering;

/// <summary>Lets a test wait until DirectWrite rasterizes the glyphs it draws the same way every time.</summary>
/// <remarks>
/// <para>
/// DirectWrite rasterizes a glyph of a size it has not seen on the machine before in a slightly different way for about
/// half a second, which moves the coverage of a few pixels along a slanted edge by one step, and in the same way ever
/// after. A Glyph Atlas keeps the pictures it first rasterized, so a frame that draws them can differ from a reference
/// drawn later in a window of its own. Tests that compare such frames pixel by pixel draw their steps here first.
/// </para>
/// </remarks>
internal static class DirectWriteSettling
{
    /// <summary>The least time, in milliseconds, that <see cref="Settle"/> keeps drawing for, which is longer than DirectWrite needs.</summary>
    private const int MinimumMilliseconds = 2000;

    /// <summary>The time, in milliseconds, after which <see cref="Settle"/> gives up.</summary>
    private const int LimitMilliseconds = 60000;

    /// <summary>Draws some steps again and again until two rounds that are a while apart show the same pixels.</summary>
    /// <param name="count">The number of steps.</param>
    /// <param name="draw">Draws a step, given its index, in a window of its own.</param>
    /// <exception cref="ArgumentNullException"><paramref name="draw"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The rounds did not settle in a minute.</exception>
    public static void Settle(int count, Func<int, FrameImage> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);

        var clock = Stopwatch.StartNew();
        byte[][]? previous = null;
        while (true)
        {
            var round = new byte[count][];
            for (var step = 0; step < count; step++)
                round[step] = draw(step).Pixels.ToArray();

            if (previous is not null && clock.ElapsedMilliseconds >= MinimumMilliseconds && round.Zip(previous).All(static pair => pair.First.AsSpan().SequenceEqual(pair.Second)))
                return;

            if (clock.ElapsedMilliseconds > LimitMilliseconds)
                throw new InvalidOperationException("DirectWrite kept rasterizing the glyphs of the steps in different ways.");

            previous = round;
        }
    }
}
