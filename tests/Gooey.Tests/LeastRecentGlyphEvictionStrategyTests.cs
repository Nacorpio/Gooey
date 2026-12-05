using Gooey.Rendering;

/// <summary>Tests which rows of a full page of a Glyph Atlas the default eviction strategy picks.</summary>
public sealed class LeastRecentGlyphEvictionStrategyTests
{
    /// <summary>Checks that the row drawn longest ago leaves, though others are lower.</summary>
    [Test]
    public async Task The_row_drawn_longest_ago_leaves()
    {
        var picked = Pick(20, new(24, 3), new(40, 9), new(24, 2));

        await Assert.That(picked).IsEqualTo((1, 1));
    }

    /// <summary>Checks that of stretches of adjacent rows, the one whose most recently drawn row is oldest leaves.</summary>
    [Test]
    public async Task Adjacent_rows_leave_together_for_a_taller_glyph()
    {
        var picked = Pick(40, new(24, 9), new(24, 1), new(24, 5), new(24, 6));

        await Assert.That(picked).IsEqualTo((2, 2));
    }

    /// <summary>Checks that a row the pass draws from never leaves, even when it stands between old rows.</summary>
    [Test]
    public async Task A_row_in_use_never_leaves()
    {
        var picked = Pick(40, new(24, 9), new(24, 0), new(24, 9), new(24, 1));

        await Assert.That(picked).IsEqualTo((2, 2));
    }

    /// <summary>Checks that empty room counts as older than any row, and that of equally old choices the lowest and topmost wins.</summary>
    [Test]
    public async Task Of_equally_old_rows_the_lowest_and_topmost_leaves()
    {
        var picked = Pick(20, new(40, 4), new(24, 4), new(24, 4));
        var empty = Pick(40, new(24, 90), new(24, long.MaxValue), new(24, 7), new(24, 80), new(24, 80));

        await Assert.That(picked).IsEqualTo((1, 1));
        await Assert.That(empty).IsEqualTo((0, 2));
    }

    /// <summary>Checks that nothing is picked when no stretch of rows that may leave is tall enough.</summary>
    [Test]
    public async Task Nothing_leaves_when_no_stretch_of_free_rows_is_tall_enough()
    {
        var picked = LeastRecentGlyphEvictionStrategy.Default.TrySelectRows([new(24, 5), new(24, 0), new(24, 5)], 40, out _, out var count);

        await Assert.That(picked).IsFalse();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Helper: asks the default strategy which rows leave.</summary>
    /// <param name="height">The height needed.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>The index of the first row picked and the number of rows.</returns>
    private static (int First, int Count) Pick(int height, params GlyphAtlasRow[] rows)
    {
        LeastRecentGlyphEvictionStrategy.Default.TrySelectRows(rows, height, out var first, out var count);

        return (first, count);
    }
}
