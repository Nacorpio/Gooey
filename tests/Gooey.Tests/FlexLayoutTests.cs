using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>
/// Tests that a flex layout places children as CSS flexbox does. The expected rectangles are what CSS gives the same
/// input with <c>box-sizing: border-box</c>, checked against headless Chrome, with each edge rounded to a whole pixel.
/// </summary>
public sealed class FlexLayoutTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>Checks that the room left over is shared in proportion to the grow factors.</summary>
    [Test]
    public async Task Growing_children_share_the_free_space_in_proportion_to_their_factors()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 400f, 50f, new FlexLayout { ColumnGap = 10f });
        var fixedChild = Child(row, 100f);
        var one = Child(row);
        var three = Child(row);
        one.SetLayoutValue(FlexLayout.Grow, 1f);
        three.SetLayoutValue(FlexLayout.Grow, 3f);

        // Free space: 400 - 100 - 2 gaps of 10 = 280, of which one gets 1/4 and the other 3/4.
        await Assert.That(Places(fixedChild, one, three)).IsEqualTo(Format(new(0f, 0f, 100f, 50f), new(110f, 0f, 70f, 50f), new(190f, 0f, 210f, 50f)));
    }

    /// <summary>Checks that grow factors that sum to less than one share only that fraction of the free space.</summary>
    [Test]
    public async Task Grow_factors_below_one_in_total_leave_part_of_the_free_space()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 400f, 10f, new FlexLayout());
        var first = Child(row, 100f);
        var second = Child(row, 100f);
        first.SetLayoutValue(FlexLayout.Grow, 0.25f);
        second.SetLayoutValue(FlexLayout.Grow, 0.25f);

        // Free space 200, factors 0.5 in total: 100 is shared, 50 each.
        await Assert.That(Places(first, second)).IsEqualTo(Format(new(0f, 0f, 150f, 10f), new(150f, 0f, 150f, 10f)));
    }

    /// <summary>Checks that children shrink in proportion to their size times their shrink factor.</summary>
    [Test]
    public async Task Shrinking_children_give_up_room_in_proportion_to_their_size()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 300f, 10f, new FlexLayout());
        var wide = Child(row, 200f);
        var narrow = Child(row, 100f);
        var rigid = Child(row, 100f);
        rigid.SetLayoutValue(FlexLayout.Shrink, 0f);

        // 100 too much, taken as 200:100 from the first two: widths 133.33 and 66.67, edges rounded to 133 and 200.
        await Assert.That(Places(wide, narrow, rigid)).IsEqualTo(Format(new(0f, 0f, 133f, 10f), new(133f, 0f, 67f, 10f), new(200f, 0f, 100f, 10f)));
    }

    /// <summary>Checks that a child stops shrinking at its minimum width, and the others give up the rest.</summary>
    [Test]
    public async Task A_child_that_shrinks_to_its_minimum_leaves_the_rest_to_the_others()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 200f, 10f, new FlexLayout());
        var held = Child(row, 200f);
        var free = Child(row, 200f);
        held.SetLayoutValue(FlexLayout.MinWidth, 150f);

        await Assert.That(Places(held, free)).IsEqualTo(Format(new(0f, 0f, 150f, 10f), new(150f, 0f, 50f, 10f)));
    }

    /// <summary>Checks that a child stops growing at its maximum width, and the others get the rest.</summary>
    [Test]
    public async Task A_child_that_grows_to_its_maximum_leaves_the_rest_to_the_others()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 400f, 10f, new FlexLayout());
        var held = Child(row);
        var second = Child(row);
        var third = Child(row);
        foreach (var child in (Element[])[held, second, third])
            child.SetLayoutValue(FlexLayout.Grow, 1f);

        held.SetLayoutValue(FlexLayout.MaxWidth, 50f);

        await Assert.That(Places(held, second, third)).IsEqualTo(Format(new(0f, 0f, 50f, 10f), new(50f, 0f, 175f, 10f), new(225f, 0f, 175f, 10f)));
    }

    /// <summary>Checks that a basis stands in for the width of a child before it grows.</summary>
    [Test]
    public async Task A_basis_replaces_the_width_a_child_starts_from()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 300f, 10f, new FlexLayout());
        var first = Child(row, 20f);
        var second = Child(row);
        first.SetLayoutValue(FlexLayout.Basis, 100f);
        second.SetLayoutValue(FlexLayout.Basis, 50f);
        second.SetLayoutValue(FlexLayout.Grow, 1f);

        await Assert.That(Places(first, second)).IsEqualTo(Format(new(0f, 0f, 100f, 10f), new(100f, 0f, 200f, 10f)));
    }

    /// <summary>Checks that without a minimum width of its own a child never shrinks below what it holds.</summary>
    [Test]
    public async Task A_child_never_shrinks_below_its_content_unless_a_minimum_says_so()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 200f, 20f, new FlexLayout());
        var holder = Child(row, 200f);
        holder.Layout = new FlexLayout();
        Child(holder, 140f).SetLayoutValue(FlexLayout.Shrink, 0f);
        var other = Child(row, 200f);

        // Each should give up 100, but the first holds 140 that cannot shrink.
        var automatic = Places(holder, other);
        holder.SetLayoutValue(FlexLayout.MinWidth, 0f);

        await Assert.That(automatic).IsEqualTo(Format(new(0f, 0f, 140f, 20f), new(140f, 0f, 60f, 20f)));
        await Assert.That(Places(holder, other)).IsEqualTo(Format(new(0f, 0f, 100f, 20f), new(100f, 0f, 100f, 20f)));
    }

    /// <summary>Checks that a basis smaller than the content of a child is raised to the content.</summary>
    [Test]
    public async Task A_basis_below_the_content_of_a_child_is_raised_to_it()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 300f, 10f, new FlexLayout());
        var holder = Child(row);
        holder.Layout = new FlexLayout();
        Child(holder, 180f, 5f).SetLayoutValue(FlexLayout.Shrink, 0f);
        var other = Child(row);
        foreach (var child in (Element[])[holder, other])
        {
            child.SetLayoutValue(FlexLayout.Basis, 0f);
            child.SetLayoutValue(FlexLayout.Grow, 1f);
        }

        await Assert.That(Places(holder, other)).IsEqualTo(Format(new(0f, 0f, 180f, 10f), new(180f, 0f, 120f, 10f)));
    }

    /// <summary>Checks that a wrapping child shrinks no further than its widest child.</summary>
    [Test]
    public async Task A_wrapping_child_shrinks_to_its_widest_child_and_wraps()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 60f, new FlexLayout());
        var holder = Child(row);
        holder.Layout = new FlexLayout { Wrap = true };
        var first = Child(holder, 80f, 10f);
        var second = Child(holder, 70f, 10f);
        var other = Child(row, 200f);

        // The holder wants 150 and shrinks to its min-content width of 80. Its two lines share its height of 60.
        await Assert.That(Places(holder, other)).IsEqualTo(Format(new(0f, 0f, 80f, 60f), new(80f, 0f, 20f, 60f)));
        await Assert.That(Places(first, second)).IsEqualTo(Format(new(0f, 0f, 80f, 10f), new(0f, 30f, 70f, 10f)));
    }

    /// <summary>Checks that the padding of a child counts into how far it shrinks, as in CSS.</summary>
    /// <param name="width">The width of the row.</param>
    /// <param name="first">The width the padded child gets.</param>
    /// <param name="second">The width the other child gets.</param>
    [Test]
    [Arguments(150f, 81f, 69f)]
    [Arguments(50f, 44f, 6f)]
    public async Task Padding_of_a_child_is_not_given_up_when_it_shrinks(float width, float first, float second)
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, width, 30f, new FlexLayout());
        var padded = Child(row, 100f);
        padded.Layout = new FlexLayout { Padding = new LayoutInsets(20f, 0f, 20f, 0f) };
        padded.SetLayoutValue(FlexLayout.MinWidth, 0f);
        var plain = Child(row, 100f);

        // Shrink is weighted by the width inside the padding, 60 against 100: CSS gives 81.25 and 68.75, then 43.75 and 6.25.
        await Assert.That(Places(padded, plain)).IsEqualTo(Format(new(0f, 0f, first, 30f), new(first, 0f, second, 30f)));
    }

    /// <summary>Checks that a basis of zero still leaves room for the padding of a child.</summary>
    [Test]
    public async Task A_basis_of_zero_still_leaves_room_for_padding()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 30f, new FlexLayout());
        var padded = Child(row);
        padded.Layout = new FlexLayout { Padding = new LayoutInsets(20f, 0f, 20f, 0f) };
        var plain = Child(row);
        foreach (var child in (Element[])[padded, plain])
        {
            child.SetLayoutValue(FlexLayout.Basis, 0f);
            child.SetLayoutValue(FlexLayout.Grow, 1f);
            child.SetLayoutValue(FlexLayout.MinWidth, 0f);
        }

        await Assert.That(Places(padded, plain)).IsEqualTo(Format(new(0f, 0f, 70f, 30f), new(70f, 0f, 30f, 30f)));
    }

    /// <summary>Checks that padding keeps children off the edges and margins keep them apart.</summary>
    [Test]
    public async Task Padding_and_margins_make_room_around_children()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 300f, 100f, new FlexLayout { Padding = new LayoutInsets(10f, 5f, 20f, 15f) });
        var first = Child(row, 50f);
        var second = Child(row);
        first.SetLayoutValue(FlexLayout.Margin, new LayoutInsets(4f, 1f, 7f, 3f));
        second.SetLayoutValue(FlexLayout.Margin, new LayoutInsets(6f, 0f, 0f, 0f));
        second.SetLayoutValue(FlexLayout.Grow, 1f);

        // Inside the padding: 270 by 80 at (10, 5). The second child gets 270 - (4 + 50 + 7) - 6 = 203.
        await Assert.That(Places(first, second)).IsEqualTo(Format(new(14f, 6f, 50f, 76f), new(77f, 5f, 203f, 80f)));
    }

    /// <summary>Checks how the free space along the line is placed.</summary>
    /// <param name="justification">The justification.</param>
    /// <param name="first">Where the first child, 20 wide, starts.</param>
    /// <param name="second">Where the second child, 20 wide, starts.</param>
    /// <param name="third">Where the third child, 20 wide, starts, in a row 100 wide.</param>
    [Test]
    [Arguments(LayoutDistribution.Start, 0f, 20f, 40f)]
    [Arguments(LayoutDistribution.End, 40f, 60f, 80f)]
    [Arguments(LayoutDistribution.Center, 20f, 40f, 60f)]
    [Arguments(LayoutDistribution.SpaceBetween, 0f, 40f, 80f)]
    [Arguments(LayoutDistribution.SpaceAround, 7f, 40f, 73f)]
    [Arguments(LayoutDistribution.SpaceEvenly, 10f, 40f, 70f)]
    [Arguments(LayoutDistribution.Stretch, 0f, 20f, 40f)]
    public async Task Justification_places_the_free_space_of_a_line(LayoutDistribution justification, float first, float second, float third)
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 10f, new FlexLayout { Justification = justification });
        Element[] children = [Child(row, 20f), Child(row, 20f), Child(row, 20f)];

        await Assert.That(Places(children)).IsEqualTo(Format(new(first, 0f, 20f, 10f), new(second, 0f, 20f, 10f), new(third, 0f, 20f, 10f)));
    }

    /// <summary>Checks that a line with a single child, or none left over, justifies as CSS falls back.</summary>
    /// <param name="justification">The justification.</param>
    /// <param name="alone">Where a single child, 20 wide, starts in a row 100 wide.</param>
    /// <param name="overflowing">Where the first of two children that overflow by 40 starts.</param>
    [Test]
    [Arguments(LayoutDistribution.End, 80f, -40f)]
    [Arguments(LayoutDistribution.Center, 40f, -20f)]
    [Arguments(LayoutDistribution.SpaceBetween, 0f, 0f)]
    [Arguments(LayoutDistribution.SpaceAround, 40f, 0f)]
    [Arguments(LayoutDistribution.SpaceEvenly, 40f, 0f)]
    public async Task Justification_falls_back_for_a_single_child_and_for_overflow(LayoutDistribution justification, float alone, float overflowing)
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var one = Container(headless, 100f, 10f, new FlexLayout { Justification = justification });
        var single = Child(one, 20f);
        var two = Container(headless, 100f, 10f, new FlexLayout { Justification = justification });
        Element[] wide = [Child(two, 80f), Child(two, 60f)];
        foreach (var child in wide)
            child.SetLayoutValue(FlexLayout.Shrink, 0f);

        await Assert.That(single.LayoutBounds.X).IsEqualTo(alone);
        await Assert.That(Places(wide)).IsEqualTo(Format(new(overflowing, 0f, 80f, 10f), new(overflowing + 80f, 0f, 60f, 10f)));
    }

    /// <summary>Checks how children are placed across the line, by the layout and by each child itself.</summary>
    [Test]
    public async Task Alignment_places_each_child_across_the_line()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 200f, 40f, new FlexLayout());
        Element[] children = [Child(row, 10f), Child(row, 10f, 10f), Child(row, 10f, 10f), Child(row, 10f, 10f), Child(row, 10f), Child(row, 10f), Child(row, 10f, 50f), Child(row, 10f)];
        children[2].SetLayoutValue(FlexLayout.SelfAlignment, LayoutAlignment.Center);
        children[3].SetLayoutValue(FlexLayout.SelfAlignment, LayoutAlignment.End);
        children[4].SetLayoutValue(FlexLayout.MaxHeight, 25f);
        children[5].SetLayoutValue(FlexLayout.MinHeight, 60f);
        children[6].SetLayoutValue(FlexLayout.SelfAlignment, LayoutAlignment.Center);
        children[7].SetLayoutValue(FlexLayout.Margin, new LayoutInsets(0f, 3f, 0f, 4f));

        await Assert.That(Places(children)).IsEqualTo(Format(
            new(0f, 0f, 10f, 40f),
            new(10f, 0f, 10f, 10f),
            new(20f, 15f, 10f, 10f),
            new(30f, 30f, 10f, 10f),
            new(40f, 0f, 10f, 25f),
            new(50f, 0f, 10f, 60f),
            new(60f, -5f, 10f, 50f),
            new(70f, 3f, 10f, 33f)));
    }

    /// <summary>Checks that the alignment of the layout holds for children that set none.</summary>
    [Test]
    public async Task The_alignment_of_the_layout_holds_for_children_without_their_own()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 200f, 40f, new FlexLayout { Alignment = LayoutAlignment.Center });
        var centered = Child(row, 10f, 10f);
        var stretched = Child(row, 10f);
        centered.SetLayoutValue(FlexLayout.Margin, new LayoutInsets(0f, 4f, 0f, 0f));
        stretched.SetLayoutValue(FlexLayout.SelfAlignment, LayoutAlignment.Stretch);

        await Assert.That(Places(centered, stretched)).IsEqualTo(Format(new(0f, 17f, 10f, 10f), new(10f, 0f, 10f, 40f)));
    }

    /// <summary>Checks that children that do not fit start new lines, each as tall as its tallest child, with the gaps between them.</summary>
    [Test]
    public async Task Wrapping_starts_a_new_line_where_the_next_child_does_not_fit()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 250f, 0f, new FlexLayout { Wrap = true, ColumnGap = 10f, RowGap = 5f });
        Element[] children = [Child(row, 100f, 20f), Child(row, 100f, 30f), Child(row, 100f, 10f), Child(row, 300f, 10f)];
        children[2].SetLayoutValue(FlexLayout.Grow, 1f);

        await Assert.That(Places(children)).IsEqualTo(Format(new(0f, 0f, 100f, 20f), new(110f, 0f, 100f, 30f), new(0f, 35f, 250f, 10f), new(0f, 50f, 250f, 10f)));
        await Assert.That(row.LayoutBounds.Height).IsEqualTo(60f);
    }

    /// <summary>Checks how the lines of a wrapping layout share the room across them.</summary>
    /// <param name="alignment">The distribution of the lines.</param>
    /// <param name="first">Where the first line, 10 high, goes in a row 100 high.</param>
    /// <param name="second">Where the second line, 20 high, goes.</param>
    [Test]
    [Arguments(LayoutDistribution.Start, 0f, 14f)]
    [Arguments(LayoutDistribution.End, 66f, 80f)]
    [Arguments(LayoutDistribution.Center, 33f, 47f)]
    [Arguments(LayoutDistribution.SpaceBetween, 0f, 80f)]
    [Arguments(LayoutDistribution.SpaceAround, 17f, 64f)]
    [Arguments(LayoutDistribution.SpaceEvenly, 22f, 58f)]
    public async Task Line_alignment_places_the_lines_of_a_wrapping_layout(LayoutDistribution alignment, float first, float second)
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 100f, new FlexLayout { Wrap = true, RowGap = 4f, LineAlignment = alignment });
        Element[] children = [Child(row, 60f, 10f), Child(row, 60f, 20f)];

        await Assert.That(Places(children)).IsEqualTo(Format(new(0f, first, 60f, 10f), new(0f, second, 60f, 20f)));
    }

    /// <summary>Checks that by default the lines share the room across them, and stretched children fill their line.</summary>
    [Test]
    public async Task Lines_stretch_to_share_the_room_across_them_by_default()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 100f, new FlexLayout { Wrap = true, RowGap = 4f });
        Element[] children = [Child(row, 60f, 10f), Child(row, 60f)];

        // 100 - 4 - 10 leaves 86, 43 for each line.
        await Assert.That(Places(children)).IsEqualTo(Format(new(0f, 0f, 60f, 10f), new(0f, 57f, 60f, 43f)));
    }

    /// <summary>Checks that lines that overflow center over both edges, and that distributing free space falls back to the start.</summary>
    /// <param name="alignment">The distribution of the lines.</param>
    /// <param name="first">Where the first of two lines of 20 goes in a row 20 high.</param>
    [Test]
    [Arguments(LayoutDistribution.Center, -10f)]
    [Arguments(LayoutDistribution.SpaceAround, 0f)]
    public async Task Lines_that_overflow_are_placed_as_css_falls_back(LayoutDistribution alignment, float first)
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var row = Container(headless, 100f, 20f, new FlexLayout { Wrap = true, LineAlignment = alignment });
        Element[] children = [Child(row, 60f, 20f), Child(row, 60f, 20f)];

        await Assert.That(Places(children)).IsEqualTo(Format(new(0f, first, 60f, 20f), new(0f, first + 20f, 60f, 20f)));
    }

    /// <summary>Checks that a column places children below each other, grows them downwards and stretches them across.</summary>
    [Test]
    public async Task A_column_grows_children_downwards()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var column = Container(headless, 100f, 200f, new FlexLayout { Axis = LayoutAxis.Vertical, RowGap = 10f });
        Element[] children = [Child(column, 0f, 30f), Child(column, 40f), Child(column, 0f, 20f)];
        children[1].SetLayoutValue(FlexLayout.Grow, 1f);
        children[2].SetLayoutValue(FlexLayout.Margin, new LayoutInsets(5f, 0f, 0f, 0f));

        await Assert.That(Places(children)).IsEqualTo(Format(new(0f, 0f, 100f, 30f), new(0f, 40f, 40f, 130f), new(5f, 180f, 95f, 20f)));
    }

    /// <summary>Checks that a column without a height of its own is as tall as its children start out, with a basis of zero raised to the content only while no minimum says otherwise.</summary>
    [Test]
    public async Task A_column_without_a_height_is_as_tall_as_its_children_start_out()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var column = Container(headless, 100f, 0f, new FlexLayout { Axis = LayoutAxis.Vertical });
        var content = Child(column);
        var collapsed = Child(column);
        var plain = Child(column, 0f, 15f);
        plain.SetLayoutValue(FlexLayout.Grow, 1f);
        foreach (var holder in (Element[])[content, collapsed])
        {
            holder.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
            holder.SetLayoutValue(FlexLayout.Basis, 0f);
            holder.SetLayoutValue(FlexLayout.Grow, 1f);
        }

        Child(content, 0f, 30f);
        Child(collapsed, 0f, 20f);
        collapsed.SetLayoutValue(FlexLayout.MinHeight, 0f);

        await Assert.That(column.LayoutBounds.Height).IsEqualTo(45f);
        await Assert.That(Places(content, collapsed, plain)).IsEqualTo(Format(new(0f, 0f, 100f, 30f), new(0f, 30f, 100f, 0f), new(0f, 30f, 100f, 15f)));
    }

    /// <summary>Checks that a column grows its children into a minimum height it has as a child itself.</summary>
    [Test]
    public async Task A_column_grows_children_into_its_minimum_height()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var outer = Container(headless, 100f, 0f, new FlexLayout { Axis = LayoutAxis.Vertical });
        var column = Child(outer);
        column.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
        column.SetLayoutValue(FlexLayout.MinHeight, 100f);
        Element[] children = [Child(column, 0f, 20f), Child(column)];
        children[1].SetLayoutValue(FlexLayout.Grow, 1f);

        await Assert.That(Places(children)).IsEqualTo(Format(new(0f, 0f, 100f, 20f), new(0f, 20f, 100f, 80f)));
    }

    /// <summary>Checks that in a column too, a child shrinks no further than its content.</summary>
    [Test]
    public async Task A_column_child_never_shrinks_below_its_content()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var column = Container(headless, 100f, 50f, new FlexLayout { Axis = LayoutAxis.Vertical });
        var holder = Child(column);
        holder.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
        Child(holder, 0f, 40f).SetLayoutValue(FlexLayout.Shrink, 0f);
        var other = Child(column, 0f, 40f);

        await Assert.That(Places(holder, other)).IsEqualTo(Format(new(0f, 0f, 100f, 40f), new(0f, 40f, 100f, 10f)));
    }

    /// <summary>Checks that a wrapping column starts new columns, which share the width.</summary>
    [Test]
    public async Task A_wrapping_column_starts_new_columns()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var column = Container(headless, 200f, 50f, new FlexLayout { Axis = LayoutAxis.Vertical, Wrap = true, ColumnGap = 5f });
        Element[] children = [Child(column, 20f, 30f), Child(column, 40f, 30f)];

        // 200 - 5 - 60 leaves 135, 67.5 for each column: the second starts at 20 + 67.5 + 5 = 92.5, rounded up.
        await Assert.That(Places(children)).IsEqualTo(Format(new(0f, 0f, 20f, 30f), new(93f, 0f, 40f, 30f)));
    }

    /// <summary>Checks that a layout without a size of its own wants what its children, margins, gaps and padding take.</summary>
    [Test]
    public async Task A_flex_layout_without_a_size_wants_the_room_of_its_content()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        var row = (Element)headless.Window.AddBox(default, Color.White);
        row.Layout = new FlexLayout { ColumnGap = 3f, Padding = new LayoutInsets(2f) };
        var small = Child(row, 10f, 10f);
        small.SetLayoutValue(FlexLayout.Margin, new LayoutInsets(1f, 0f, 1f, 0f));
        var column = Child(row);
        column.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
        Element[] inner = [Child(column, 25f, 12f), Child(column, 15f, 6f)];

        await Assert.That(row.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 44f, 22f));
        await Assert.That(Places(small, column)).IsEqualTo(Format(new(3f, 2f, 10f, 10f), new(17f, 2f, 25f, 18f)));
        await Assert.That(Places(inner)).IsEqualTo(Format(new(0f, 0f, 25f, 12f), new(0f, 12f, 15f, 6f)));
    }

    /// <summary>Checks that a row without a width counts what children with a basis hold, not the basis alone.</summary>
    [Test]
    public async Task A_row_without_a_width_makes_room_for_the_content_of_children_with_a_basis()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        headless.Window.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        var row = (Element)headless.Window.AddBox(default, Color.White);
        row.Layout = new FlexLayout();
        var growing = Child(row);
        var rigid = Child(row);
        growing.Layout = new FlexLayout();
        rigid.Layout = new FlexLayout();
        Child(growing, 30f, 5f);
        Child(rigid, 10f, 5f);
        growing.SetLayoutValue(FlexLayout.Basis, 0f);
        growing.SetLayoutValue(FlexLayout.Grow, 1f);
        rigid.SetLayoutValue(FlexLayout.Basis, 100f);

        await Assert.That(row.LayoutBounds).IsEqualTo(new Rect(0f, 0f, 40f, 5f));
        await Assert.That(Places(growing, rigid)).IsEqualTo(Format(new(0f, 0f, 30f, 5f), new(30f, 0f, 10f, 5f)));
    }

    /// <summary>Checks that a wrapping row in a column is as tall as the lines its width gives it.</summary>
    [Test]
    public async Task A_wrapping_row_is_as_tall_as_its_lines()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var outer = Container(headless, 100f, 100f, new FlexLayout());
        var column = Child(outer, 60f);
        column.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
        var wrapping = Child(column);
        wrapping.Layout = new FlexLayout { Wrap = true };
        Element[] tiles = [Child(wrapping, 35f, 10f), Child(wrapping, 35f, 10f)];
        var rest = Child(column);
        rest.SetLayoutValue(FlexLayout.Grow, 1f);

        await Assert.That(Places(wrapping, rest)).IsEqualTo(Format(new(0f, 0f, 60f, 20f), new(0f, 20f, 60f, 80f)));
        await Assert.That(Places(tiles)).IsEqualTo(Format(new(0f, 0f, 35f, 10f), new(0f, 10f, 35f, 10f)));
    }

    /// <summary>Checks an app shell with a chat column against what CSS gives the same tree.</summary>
    [Test]
    public async Task An_app_shell_with_a_chat_column_lays_out_as_in_css()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(320, 200));
        headless.Window.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
        var window = headless.Window;
        var bar = (Element)window.AddBox(new Rect(0f, 0f, 0f, 30f), Color.White);
        bar.Layout = new FlexLayout { Padding = new LayoutInsets(4f), ColumnGap = 4f };
        bar.SetLayoutValue(FlexLayout.Shrink, 0f);
        Element[] tools = [Child(bar, 22f), Child(bar)];
        tools[1].SetLayoutValue(FlexLayout.Grow, 1f);

        var body = window.AddGroup();
        body.Layout = new FlexLayout();
        body.SetLayoutValue(FlexLayout.Grow, 1f);
        body.SetLayoutValue(FlexLayout.MinHeight, 0f);
        var side = Child(body, 80f);
        var chat = Child(body);
        chat.Layout = new FlexLayout { Axis = LayoutAxis.Vertical, Padding = new LayoutInsets(6f), RowGap = 6f, Justification = LayoutDistribution.End };
        chat.SetLayoutValue(FlexLayout.Grow, 1f);
        chat.SetLayoutValue(FlexLayout.MinWidth, 0f);
        var mine = Child(chat);
        mine.Layout = new FlexLayout { Justification = LayoutDistribution.End };
        var bubble = Child(mine, 120f, 24f);
        var theirs = Child(chat);
        theirs.Layout = new FlexLayout();
        var reply = Child(theirs, 150f, 24f);

        await Assert.That(Places(bar, body)).IsEqualTo(Format(new(0f, 0f, 320f, 30f), new(0f, 30f, 320f, 170f)));
        await Assert.That(Places(tools)).IsEqualTo(Format(new(4f, 4f, 22f, 22f), new(30f, 4f, 286f, 22f)));
        await Assert.That(Places(side, chat)).IsEqualTo(Format(new(0f, 0f, 80f, 170f), new(80f, 0f, 240f, 170f)));
        await Assert.That(Places(mine, theirs)).IsEqualTo(Format(new(6f, 110f, 228f, 24f), new(6f, 140f, 228f, 24f)));
        await Assert.That(Places(bubble, reply)).IsEqualTo(Format(new(108f, 0f, 120f, 24f), new(0f, 0f, 150f, 24f)));
    }

    /// <summary>Helper: adds a Box with a flex layout to a window, which leaves it where it is put.</summary>
    /// <param name="headless">The window.</param>
    /// <param name="width">The width, or <c>0</c> for none.</param>
    /// <param name="height">The height, or <c>0</c> for none.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>The Box.</returns>
    private static Element Container(HeadlessWindow headless, float width, float height, FlexLayout layout)
    {
        Element box = headless.Window.AddBox(new Rect(0f, 0f, width, height), Color.White);
        box.Layout = layout;

        return box;
    }

    /// <summary>Helper: adds a Box to an Element.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="width">The width, or <c>0</c> for none.</param>
    /// <param name="height">The height, or <c>0</c> for none.</param>
    /// <returns>The Box.</returns>
    private static Element Child(Element parent, float width = 0f, float height = 0f) => parent.AddBox(new Rect(0f, 0f, width, height), Color.Black);

    /// <summary>Helper: writes where Elements are as text.</summary>
    /// <param name="elements">The Elements.</param>
    /// <returns>The text.</returns>
    private static string Places(params Element[] elements) => Format([.. elements.Select(static element => element.LayoutBounds)]);

    /// <summary>Helper: writes rectangles as text, in the order given.</summary>
    /// <param name="rectangles">The rectangles.</param>
    /// <returns>The text.</returns>
    private static string Format(params Rect[] rectangles) => string.Join("; ", rectangles);
}
