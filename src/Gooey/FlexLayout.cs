using System.Buffers;

namespace Gooey;

/// <summary>A layout that places children as CSS flexbox does: along an axis, growing and shrinking to share the room, wrapping onto new lines.</summary>
/// <remarks>
/// <para>
/// Every direction is logical. A <see cref="FlexDirection.Row"/> runs from the start of a line to its end, and a flow
/// direction on the Element or an ancestor (<see cref="Element.FlowDirection"/>) mirrors it for right-to-left languages,
/// so the same code serves Arabic and Hebrew. No member of the layout says left or right.
/// </para>
/// <para>
/// Each child sets what it asks of the layout with the layout properties of this type: <see cref="Grow"/>,
/// <see cref="Shrink"/>, <see cref="Basis"/>, <see cref="Margin"/>, <see cref="AlignSelf"/> and the smallest and largest
/// sizes. The size a child was given on the main axis is its basis unless <see cref="Basis"/> says otherwise, and a size of
/// <c>0</c> means it takes its size from what it holds, as CSS <c>auto</c> does.
/// </para>
/// <para>
/// Sizes, free room and lines are resolved by the algorithm of CSS Flexbox, so a layout gives the rectangles a browser
/// gives for the same input, fractions of a pixel included. Where CSS takes the automatic smallest size of an item from its
/// minimum content, this layout takes it from the size the item wants with no limit along the axis. They differ for an item
/// that holds a shrinkable layout of its own, so give such an item a smallest size. Auto margins and baseline alignment are
/// not supported.
/// </para>
/// <para>
/// The layout uses only the public <see cref="ILayout"/> protocol (ADR-0004), and allocates nothing once warm.
/// </para>
/// </remarks>
/// <example>
/// A chat: a message list that takes the room the composer leaves, above a composer whose field grows.
/// <code language="csharp">
/// window.Layout = new FlexLayout { Direction = FlexDirection.Column };
///
/// var messages = window.AddGroup();
/// messages.SetLayoutValue(FlexLayout.Grow, 1f);
/// messages.SetLayoutValue(FlexLayout.MinHeight, 0f);
///
/// var composer = window.AddBox(new Rect(0f, 0f, 0f, 48f), Color.White);
/// composer.Layout = new FlexLayout { Gap = 8f, Padding = new LayoutThickness(8f), AlignItems = LayoutAlignment.Center };
/// var field = composer.AddBox(new Rect(0f, 0f, 0f, 32f), Color.Black);
/// ((Element)field).SetLayoutValue(FlexLayout.Grow, 1f);
/// composer.AddBox(new Rect(0f, 0f, 32f, 32f), Color.Black);
///
/// window.FlowDirection = FlowDirection.Rtl; // The send button now sits at the left, the field at the right.
/// </code>
/// </example>
public sealed record FlexLayout : ILayout
{
    /// <summary>The number of items whose scratch space lives on the stack, which is enough for nearly every container.</summary>
    private const int StackItems = 24;

    /// <summary>The distance below which two sizes along the axis count as the same.</summary>
    private const float Tolerance = 1e-4f;

    /// <summary>The layout property for how much of the free room a child takes along the main axis, relative to the other children that grow. The default is <c>0</c>: it does not grow. A negative value counts as <c>0</c>.</summary>
    public static readonly LayoutProperty<float> Grow = new(0f);

    /// <summary>The layout property for how much of the missing room a child gives up along the main axis, relative to the other children, weighted by their basis. The default is <c>1</c>. A negative value counts as <c>0</c>.</summary>
    public static readonly LayoutProperty<float> Shrink = new(1f);

    /// <summary>The layout property for the size of a child along the main axis before room is shared out, in physical pixels. The default is <see langword="null"/>: the size the child was given, or else the size it wants.</summary>
    public static readonly LayoutProperty<float?> Basis = new(null);

    /// <summary>The layout property for the room around a child that no other child may take. The default is no room.</summary>
    public static readonly LayoutProperty<LayoutThickness> Margin = new(default);

    /// <summary>The layout property for where a child goes across the axis, in place of <see cref="AlignItems"/>. The default is <see langword="null"/>: <see cref="AlignItems"/> decides.</summary>
    public static readonly LayoutProperty<LayoutAlignment?> AlignSelf = new(null);

    /// <summary>The layout property for the smallest width of a child. The default is <see langword="null"/>: along the main axis the smaller of the size it was given and the size it wants, and across it none.</summary>
    public static readonly LayoutProperty<float?> MinWidth = new(null);

    /// <summary>The layout property for the smallest height of a child. The default is <see langword="null"/>: along the main axis the smaller of the size it was given and the size it wants, and across it none.</summary>
    public static readonly LayoutProperty<float?> MinHeight = new(null);

    /// <summary>The layout property for the largest width of a child. The default is <see langword="null"/>: no limit.</summary>
    public static readonly LayoutProperty<float?> MaxWidth = new(null);

    /// <summary>The layout property for the largest height of a child. The default is <see langword="null"/>: no limit.</summary>
    public static readonly LayoutProperty<float?> MaxHeight = new(null);

    /// <summary>Gets the axis the children are placed along. The default is <see cref="FlexDirection.Row"/>.</summary>
    public FlexDirection Direction { get; init; } = FlexDirection.Row;

    /// <summary>Gets whether children that do not fit move onto new lines. The default is <see cref="FlexWrap.NoWrap"/>.</summary>
    public FlexWrap Wrap { get; init; } = FlexWrap.NoWrap;

    /// <summary>Gets the room between neighboring children on a line, in physical pixels. The default is <c>0</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a negative, infinite or undefined value.</exception>
    public float ItemGap
    {
        get;
        init
        {
            VerifyExtent(value, nameof(value));
            field = value;
        }
    }

    /// <summary>Gets the room between neighboring lines, in physical pixels. The default is <c>0</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a negative, infinite or undefined value.</exception>
    public float LineGap
    {
        get;
        init
        {
            VerifyExtent(value, nameof(value));
            field = value;
        }
    }

    /// <summary>Sets <see cref="ItemGap"/> and <see cref="LineGap"/> to one value. Reading it gives <see cref="ItemGap"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a negative, infinite or undefined value.</exception>
    public float Gap
    {
        get => ItemGap;
        init
        {
            ItemGap = value;
            LineGap = value;
        }
    }

    /// <summary>Gets the room between the edges of the Element and its children. The default is no room.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A side is set to a negative, infinite or undefined value.</exception>
    public LayoutThickness Padding
    {
        get;
        init
        {
            VerifyExtent(value.Start, nameof(value));
            VerifyExtent(value.Top, nameof(value));
            VerifyExtent(value.End, nameof(value));
            VerifyExtent(value.Bottom, nameof(value));
            field = value;
        }
    }

    /// <summary>Gets where each child goes across the axis within its line. The default is <see cref="LayoutAlignment.Stretch"/>.</summary>
    public LayoutAlignment AlignItems { get; init; } = LayoutAlignment.Stretch;

    /// <summary>Gets how the room left on a line along the axis is shared out. The default is <see cref="FlexDistribution.Start"/>.</summary>
    public FlexDistribution JustifyContent { get; init; } = FlexDistribution.Start;

    /// <summary>Gets how the room left across the axis is shared out between lines. The default is <see cref="FlexDistribution.Stretch"/>.</summary>
    public FlexDistribution AlignContent { get; init; } = FlexDistribution.Stretch;

    /// <inheritdoc/>
    public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints) => Resolve(children, constraints, place: false);

    /// <inheritdoc/>
    public void Arrange(LayoutChildren children, LayoutSize size) => Resolve(children, LayoutConstraints.Tight(size), place: true);

    /// <summary>Throws unless a number can be a distance.</summary>
    /// <param name="value">The number.</param>
    /// <param name="name">The name of the parameter.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative, infinite or undefined.</exception>
    private static void VerifyExtent(float value, string name)
    {
        if (!(value >= 0f) || float.IsPositiveInfinity(value))
            throw new ArgumentOutOfRangeException(name, value, "The distance must be zero or more.");
    }

    /// <summary>Gets a number or <c>0</c> where it is negative or undefined.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The number, or <c>0</c>.</returns>
    private static float NonNegative(float value) => value > 0f ? value : 0f;

    /// <summary>Brings a size within a smallest and a largest, where the smallest wins.</summary>
    /// <param name="value">The size.</param>
    /// <param name="min">The smallest size.</param>
    /// <param name="max">The largest size.</param>
    /// <returns>The size within the limits.</returns>
    private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(value, max));

    /// <summary>Works out how much room to leave before the first of some items, and between them, after a distribution.</summary>
    /// <param name="how">The distribution.</param>
    /// <param name="free">The room left, which may be negative.</param>
    /// <param name="count">The number of items.</param>
    /// <param name="offset">The room before the first item.</param>
    /// <param name="spacing">The room added to each gap between neighbors.</param>
    private static void Distribute(FlexDistribution how, float free, int count, out float offset, out float spacing)
    {
        offset = 0f;
        spacing = 0f;

        // Room that is missing is not shared: spread out items pack at the start, so none starts before the edge. Only plain centering overflows on both sides.
        if (free < 0f)
        {
            how = how switch
            {
                FlexDistribution.SpaceAround or FlexDistribution.SpaceEvenly or FlexDistribution.SpaceBetween or FlexDistribution.Stretch => FlexDistribution.Start,
                _ => how,
            };
        }

        switch (how)
        {
            case FlexDistribution.End:
                offset = free;
                break;
            case FlexDistribution.Center:
                offset = free / 2f;
                break;
            case FlexDistribution.SpaceBetween when count > 1:
                spacing = free / (count - 1);
                break;
            case FlexDistribution.SpaceAround:
                spacing = free / count;
                offset = spacing / 2f;
                break;
            case FlexDistribution.SpaceEvenly:
                spacing = free / (count + 1);
                offset = spacing;
                break;
        }
    }

    /// <summary>Measures the children within some constraints, or places them in a size that the constraints allow only.</summary>
    /// <param name="children">The children.</param>
    /// <param name="constraints">The constraints, in physical pixels.</param>
    /// <param name="place">Whether to arrange the children.</param>
    /// <returns>The size the layout wants.</returns>
    private LayoutSize Resolve(LayoutChildren children, LayoutConstraints constraints, bool place)
    {
        var isRow = Direction == FlexDirection.Row;
        var count = children.Count;
        var padMain = isRow ? Padding.Inline : Padding.Block;
        var padCross = isRow ? Padding.Block : Padding.Inline;
        var minMain = NonNegative((isRow ? constraints.MinWidth : constraints.MinHeight) - padMain);
        var maxMain = Math.Max(minMain, (isRow ? constraints.MaxWidth : constraints.MaxHeight) - padMain);
        var minCross = NonNegative((isRow ? constraints.MinHeight : constraints.MinWidth) - padCross);
        var maxCross = Math.Max(minCross, (isRow ? constraints.MaxHeight : constraints.MaxWidth) - padCross);
        if (count == 0)
            return Compose(isRow, minMain, minCross, padMain, padCross);

        Item[]? rentedItems = null;
        Line[]? rentedLines = null;
        try
        {
            Span<Item> items = count <= StackItems ? stackalloc Item[StackItems] : (rentedItems = ArrayPool<Item>.Shared.Rent(count));
            Span<Line> lines = count <= StackItems ? stackalloc Line[StackItems] : (rentedLines = ArrayPool<Line>.Shared.Rent(count));
            items = items[..count];

            var crossDefinite = minCross == maxCross;
            var reverse = Wrap == FlexWrap.WrapReverse;
            var wanted = 0f;
            for (var i = 0; i < count; i++)
            {
                Load(children[i], ref items[i], isRow, maxCross, reverse);
                wanted += items[i].Hypothetical + items[i].MarginMainStart + items[i].MarginMainEnd;
            }

            wanted += ItemGap * (count - 1);
            var main = Clamp(wanted, minMain, maxMain);
            var lineCount = Wrap == FlexWrap.NoWrap ? Single(lines, count) : Break(items, lines, main);
            for (var l = 0; l < lineCount; l++)
                ResolveFlexibleLengths(items[lines[l].First..lines[l].End], main);

            var single = Wrap == FlexWrap.NoWrap;
            var contentCross = 0f;
            for (var l = 0; l < lineCount; l++)
            {
                ref var line = ref lines[l];
                var lineCross = 0f;
                for (var i = line.First; i < line.End; i++)
                {
                    ref var item = ref items[i];
                    if (item.OwnCross <= 0f && single && crossDefinite && item.Align == LayoutAlignment.Stretch)
                        continue;

                    MeasureCross(children[i], ref item, isRow, maxCross);
                    lineCross = Math.Max(lineCross, item.Cross + item.MarginCrossStart + item.MarginCrossEnd);
                }

                line.Cross = lineCross;
                contentCross += lineCross;
            }

            contentCross += LineGap * (lineCount - 1);
            var cross = crossDefinite ? minCross : Clamp(contentCross, minCross, maxCross);
            if (single)
            {
                // A single line fills the container, once the container knows its size across.
                lines[0].Cross = cross;
                contentCross = cross;
            }

            if (place)
                Place(children, items, lines[..lineCount], isRow, main, cross, contentCross, reverse);

            return Compose(isRow, main, cross, padMain, padCross);
        }
        finally
        {
            if (rentedItems is not null)
                ArrayPool<Item>.Shared.Return(rentedItems);

            if (rentedLines is not null)
                ArrayPool<Line>.Shared.Return(rentedLines);
        }
    }

    /// <summary>Gets the size of the Element from the room its content takes.</summary>
    /// <param name="isRow">Whether the main axis is the flow of a line.</param>
    /// <param name="main">The room along the main axis, without padding.</param>
    /// <param name="cross">The room across it, without padding.</param>
    /// <param name="padMain">The padding along the main axis.</param>
    /// <param name="padCross">The padding across it.</param>
    /// <returns>The size.</returns>
    private static LayoutSize Compose(bool isRow, float main, float cross, float padMain, float padCross) =>
        isRow ? new LayoutSize(main + padMain, cross + padCross) : new LayoutSize(cross + padCross, main + padMain);

    /// <summary>Puts all items on one line.</summary>
    /// <param name="lines">The lines.</param>
    /// <param name="count">The number of items.</param>
    /// <returns>The number of lines, which is <c>1</c>.</returns>
    private static int Single(Span<Line> lines, int count)
    {
        lines[0] = new Line { First = 0, End = count };

        return 1;
    }

    /// <summary>Breaks the items into lines, so no line holds more than fits along the axis, unless it holds one item.</summary>
    /// <param name="items">The items.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="main">The room along the main axis, without padding.</param>
    /// <returns>The number of lines.</returns>
    private int Break(Span<Item> items, Span<Line> lines, float main)
    {
        var lineCount = 0;
        var first = 0;
        var used = 0f;
        for (var i = 0; i < items.Length; i++)
        {
            var outer = items[i].Hypothetical + items[i].MarginMainStart + items[i].MarginMainEnd;
            if (i > first && used + ItemGap + outer > main + Tolerance)
            {
                lines[lineCount++] = new Line { First = first, End = i };
                first = i;
                used = 0f;
            }

            used += (i > first ? ItemGap : 0f) + outer;
        }

        lines[lineCount++] = new Line { First = first, End = items.Length };

        return lineCount;
    }

    /// <summary>Reads what a child asks of the layout, and works out the size it would like along the main axis.</summary>
    /// <param name="child">The child.</param>
    /// <param name="item">The item to fill in.</param>
    /// <param name="isRow">Whether the main axis is the flow of a line.</param>
    /// <param name="maxCross">The largest room across the axis.</param>
    /// <param name="reverse">Whether lines follow each other from the cross end.</param>
    private void Load(LayoutChild child, ref Item item, bool isRow, float maxCross, bool reverse)
    {
        var margin = child.Get(Margin);
        var own = child.OwnSize;
        var basis = child.Get(Basis);
        var min = isRow ? child.Get(MinWidth) : child.Get(MinHeight);
        var max = isRow ? child.Get(MaxWidth) : child.Get(MaxHeight);
        var ownMain = isRow ? own.Width : own.Height;

        item = default;
        item.Grow = NonNegative(child.Get(Grow));
        item.Shrink = NonNegative(child.Get(Shrink));
        item.OwnCross = isRow ? own.Height : own.Width;
        item.MinCross = NonNegative((isRow ? child.Get(MinHeight) : child.Get(MinWidth)) ?? 0f);
        item.MaxCross = (isRow ? child.Get(MaxHeight) : child.Get(MaxWidth)) ?? float.PositiveInfinity;
        item.Align = child.Get(AlignSelf) ?? AlignItems;

        (item.MarginMainStart, item.MarginMainEnd, item.MarginCrossStart, item.MarginCrossEnd) = isRow
            ? (margin.Start, margin.End, margin.Top, margin.Bottom)
            : (margin.Top, margin.Bottom, margin.Start, margin.End);
        if (reverse)
            (item.MarginCrossStart, item.MarginCrossEnd) = (item.MarginCrossEnd, item.MarginCrossStart);

        var hasBasis = basis is { } given && float.IsFinite(given);
        var needsContent = min is null && ownMain > 0f;
        if (!hasBasis && ownMain <= 0f || min is null)
        {
            // What the item wants with no limit along the axis is its size when nothing sets one, and its automatic smallest.
            var probe = child.Measure(isRow
                ? new LayoutConstraints(0f, float.PositiveInfinity, 0f, maxCross)
                : new LayoutConstraints(0f, maxCross, 0f, float.PositiveInfinity));
            item.ProbeMain = isRow ? probe.Width : probe.Height;
            item.ProbeCross = isRow ? probe.Height : probe.Width;
            item.Probed = true;
            if (needsContent)
            {
                // The probe holds the size the child was given, so what it holds is asked apart from that.
                var content = child.MeasureContent(
                    isRow ? new LayoutConstraints(0f, float.PositiveInfinity, 0f, maxCross) : new LayoutConstraints(0f, maxCross, 0f, float.PositiveInfinity),
                    isRow ? LayoutAxis.Horizontal : LayoutAxis.Vertical);
                item.ContentMain = isRow ? content.Width : content.Height;
            }
        }

        if (!needsContent)
            item.ContentMain = item.ProbeMain;

        item.Max = max is { } largest && !float.IsNaN(largest) ? Math.Max(largest, 0f) : float.PositiveInfinity;
        item.Base = NonNegative(hasBasis ? basis!.Value : ownMain > 0f ? ownMain : item.ProbeMain);
        item.Min = min is { } smallest && !float.IsNaN(smallest)
            ? NonNegative(smallest)
            : Math.Min(ownMain > 0f ? ownMain : float.PositiveInfinity, Math.Min(item.ContentMain, item.Max));
        item.Hypothetical = Clamp(item.Base, item.Min, item.Max);
    }

    /// <summary>Shares the room of one line out between its items, as the CSS algorithm for resolving flexible lengths does.</summary>
    /// <param name="line">The items of the line.</param>
    /// <param name="main">The room along the main axis, without padding.</param>
    private void ResolveFlexibleLengths(Span<Item> line, float main)
    {
        var gaps = ItemGap * (line.Length - 1);
        var hypothetical = gaps;
        foreach (ref readonly var item in line)
            hypothetical += item.Hypothetical + item.MarginMainStart + item.MarginMainEnd;

        var growing = hypothetical < main;
        var unfrozen = 0;
        for (var i = 0; i < line.Length; i++)
        {
            ref var item = ref line[i];
            var factor = growing ? item.Grow : item.Shrink;
            item.Frozen = factor == 0f || (growing ? item.Base > item.Hypothetical : item.Base < item.Hypothetical);
            item.Target = item.Frozen ? item.Hypothetical : item.Base;
            unfrozen += item.Frozen ? 0 : 1;
        }

        var initial = Free(line, main, gaps);
        while (unfrozen > 0)
        {
            var remaining = Free(line, main, gaps);
            var factors = 0f;
            var scaledShrink = 0f;
            foreach (ref readonly var item in line)
            {
                if (item.Frozen)
                    continue;

                factors += growing ? item.Grow : item.Shrink;
                scaledShrink += item.Shrink * item.Base;
            }

            // Factors that add up to less than one take only that share of the room.
            if (factors < 1f && Math.Abs(initial * factors) < Math.Abs(remaining))
                remaining = initial * factors;

            var violation = 0f;
            foreach (ref var item in line)
            {
                if (item.Frozen)
                    continue;

                item.Target = item.Base;
                if (growing)
                    item.Target += remaining * item.Grow / factors;
                else if (scaledShrink > 0f)
                    item.Target += remaining * item.Shrink * item.Base / scaledShrink;

                item.Unclamped = item.Target;
                item.Target = Clamp(item.Target, item.Min, item.Max);
                violation += item.Target - item.Unclamped;
            }

            // Items that hit a limit keep it, and the rest share what that changed, until none is left to share.
            foreach (ref var item in line)
            {
                var hitLimit = violation > 0f ? item.Target > item.Unclamped : item.Target < item.Unclamped;
                if (item.Frozen || (violation != 0f && !hitLimit))
                    continue;

                item.Frozen = true;
                unfrozen--;
            }
        }
    }

    /// <summary>Gets the room a line has left after its frozen items and the base size of the others.</summary>
    /// <param name="line">The items of the line.</param>
    /// <param name="main">The room along the main axis, without padding.</param>
    /// <param name="gaps">The room the gaps between the items take.</param>
    /// <returns>The room, negative where the items do not fit.</returns>
    private static float Free(Span<Item> line, float main, float gaps)
    {
        var free = main - gaps;
        foreach (ref readonly var item in line)
            free -= (item.Frozen ? item.Target : item.Base) + item.MarginMainStart + item.MarginMainEnd;

        return free;
    }

    /// <summary>Works out the size of an item across the axis, once its size along it is known.</summary>
    /// <param name="child">The child.</param>
    /// <param name="item">The item.</param>
    /// <param name="isRow">Whether the main axis is the flow of a line.</param>
    /// <param name="maxCross">The largest room across the axis.</param>
    private static void MeasureCross(LayoutChild child, ref Item item, bool isRow, float maxCross)
    {
        if (item.OwnCross > 0f)
        {
            item.Cross = Clamp(item.OwnCross, item.MinCross, item.MaxCross);

            return;
        }

        if (item.Probed && Math.Abs(item.Target - item.ProbeMain) <= Tolerance)
        {
            item.Cross = Clamp(item.ProbeCross, item.MinCross, item.MaxCross);

            return;
        }

        var size = child.Measure(isRow
            ? new LayoutConstraints(item.Target, item.Target, 0f, maxCross)
            : new LayoutConstraints(0f, maxCross, item.Target, item.Target));
        item.Cross = Clamp(isRow ? size.Height : size.Width, item.MinCross, item.MaxCross);
    }

    /// <summary>Arranges the children, once the sizes of items and lines are known.</summary>
    /// <param name="children">The children.</param>
    /// <param name="items">The items.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="isRow">Whether the main axis is the flow of a line.</param>
    /// <param name="main">The room along the main axis, without padding.</param>
    /// <param name="cross">The room across it, without padding.</param>
    /// <param name="contentCross">The room the lines and the gaps between them take.</param>
    /// <param name="reverse">Whether lines follow each other from the cross end.</param>
    private void Place(LayoutChildren children, Span<Item> items, Span<Line> lines, bool isRow, float main, float cross, float contentCross, bool reverse)
    {
        var padMainStart = isRow ? Padding.Start : Padding.Top;
        var padCrossStart = isRow ? Padding.Top : Padding.Start;
        var align = AlignContent;

        var free = cross - contentCross;
        if (align == FlexDistribution.Stretch && free > 0f)
        {
            for (var l = 0; l < lines.Length; l++)
                lines[l].Cross += free / lines.Length;

            free = 0f;
        }

        Distribute(align, free, lines.Length, out var lineOffset, out var lineSpacing);
        var lineStart = lineOffset;
        for (var l = 0; l < lines.Length; l++)
        {
            var line = lines[l];
            var used = ItemGap * (line.End - line.First - 1);
            for (var i = line.First; i < line.End; i++)
                used += items[i].Target + items[i].MarginMainStart + items[i].MarginMainEnd;

            Distribute(JustifyContent, main - used, line.End - line.First, out var offset, out var spacing);
            var position = padMainStart + offset;
            for (var i = line.First; i < line.End; i++)
            {
                ref var item = ref items[i];
                var crossSize = item.Cross;
                var crossAt = item.MarginCrossStart;
                var room = line.Cross - item.MarginCrossStart - item.MarginCrossEnd;
                if (item.OwnCross <= 0f && item.Align == LayoutAlignment.Stretch)
                    crossSize = Clamp(room, item.MinCross, item.MaxCross);
                else if (item.Align == LayoutAlignment.Center)
                    crossAt += (room - crossSize) / 2f;
                else if (item.Align == LayoutAlignment.End)
                    crossAt += room - crossSize;

                var along = position + item.MarginMainStart;
                var across = lineStart + crossAt;
                if (reverse)
                    across = cross - across - crossSize;

                across += padCrossStart;
                children[i].Arrange(isRow
                    ? new LayoutRect(along, across, item.Target, crossSize)
                    : new LayoutRect(across, along, crossSize, item.Target));
                position += item.MarginMainStart + item.Target + item.MarginMainEnd + ItemGap + spacing;
            }

            lineStart += line.Cross + LineGap + lineSpacing;
        }
    }

    /// <summary>What the layout works out for one child.</summary>
    private struct Item
    {
        /// <summary>How much of the free room the item takes.</summary>
        public float Grow;

        /// <summary>How much of the missing room the item gives up.</summary>
        public float Shrink;

        /// <summary>The size along the main axis before room is shared out.</summary>
        public float Base;

        /// <summary>The smallest size along the main axis.</summary>
        public float Min;

        /// <summary>The largest size along the main axis.</summary>
        public float Max;

        /// <summary>The base size brought within the smallest and the largest.</summary>
        public float Hypothetical;

        /// <summary>The size along the main axis, once room is shared out.</summary>
        public float Target;

        /// <summary>The target of the latest round, before it was brought within the smallest and the largest.</summary>
        public float Unclamped;

        /// <summary>The margin at the start of the main axis.</summary>
        public float MarginMainStart;

        /// <summary>The margin at the end of the main axis.</summary>
        public float MarginMainEnd;

        /// <summary>The margin at the start of the cross axis.</summary>
        public float MarginCrossStart;

        /// <summary>The margin at the end of the cross axis.</summary>
        public float MarginCrossEnd;

        /// <summary>The size the child was given across the axis, <c>0</c> if none.</summary>
        public float OwnCross;

        /// <summary>The smallest size across the axis.</summary>
        public float MinCross;

        /// <summary>The largest size across the axis.</summary>
        public float MaxCross;

        /// <summary>The size across the axis.</summary>
        public float Cross;

        /// <summary>The size along the main axis the child wanted with no limit there.</summary>
        public float ProbeMain;

        /// <summary>The size across the axis the child wanted with no limit along the main axis.</summary>
        public float ProbeCross;

        /// <summary>The size along the main axis the child wants from what it holds, whatever size it was given there.</summary>
        public float ContentMain;

        /// <summary>Whether the child was asked what it wants with no limit along the main axis.</summary>
        public bool Probed;

        /// <summary>Whether the size along the main axis is settled.</summary>
        public bool Frozen;

        /// <summary>Where the item goes across the axis within its line.</summary>
        public LayoutAlignment Align;
    }

    /// <summary>A run of items that are placed one after another.</summary>
    private struct Line
    {
        /// <summary>The index of the first item.</summary>
        public int First;

        /// <summary>The index after the last item.</summary>
        public int End;

        /// <summary>The size of the line across the axis.</summary>
        public float Cross;
    }
}
