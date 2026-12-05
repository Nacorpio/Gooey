namespace Gooey;

/// <summary>A layout that places children along rows or columns as CSS flexbox does, in logical directions.</summary>
/// <remarks>
/// <para>
/// Children follow each other along <see cref="Axis"/>, from the start of a row or the top of a column. Each starts from
/// its <see cref="Basis"/>, or else its own size, or else the size of its content. Free room is then shared among those
/// that <see cref="Grow"/>, and room that is missing is taken from those that <see cref="Shrink"/>. With
/// <see cref="Wrap"/>, a child that does not fit starts a new line. Each value a child has for the layout is a layout
/// property, set with <see cref="Element.SetLayoutValue"/>.
/// </para>
/// <para>
/// As in CSS, a child never shrinks below the size of its content unless <see cref="MinWidth"/> or
/// <see cref="MinHeight"/> allows it. Set the minimum to <c>0</c> on a child whose content may be cut off, such as the
/// part of an app that scrolls. A size a child is given, and the padding of its layout, count as in CSS with
/// <c>box-sizing: border-box</c>.
/// </para>
/// <para>
/// The edges of every child are rounded to whole pixels, so shares such as a third of a row stay sharp and leave no
/// seams. A <see cref="FlowDirection.Mirrored"/> flow mirrors the result, so the same code serves right-to-left
/// languages.
/// </para>
/// <para>It uses only the public <see cref="ILayout"/> protocol (ADR-0004), and a pass allocates nothing once warm.</para>
/// </remarks>
/// <example>
/// A chat shell: a bar on top, a sidebar, and messages that sit at the bottom of the rest.
/// <code language="csharp">
/// window.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
/// window.AddBox(new Rect(0f, 0f, 0f, 48f), Color.Black);
///
/// Element body = window.AddGroup();
/// body.Layout = new FlexLayout();
/// body.SetLayoutValue(FlexLayout.Grow, 1f);
/// body.SetLayoutValue(FlexLayout.MinHeight, 0f);
///
/// body.AddBox(new Rect(0f, 0f, 240f, 0f), Color.White);
///
/// Element messages = body.AddGroup();
/// messages.Layout = new FlexLayout { Axis = LayoutAxis.Vertical, Justification = LayoutDistribution.End, RowGap = 8f, Padding = new LayoutInsets(12f) };
/// messages.SetLayoutValue(FlexLayout.Grow, 1f);
/// messages.SetLayoutValue(FlexLayout.MinWidth, 0f);
/// </code>
/// </example>
public sealed record FlexLayout : ILayout
{
    /// <summary>How far past the room of a line the children may reach before one wraps, which absorbs rounding errors.</summary>
    private const float Tolerance = 1f / 64f;

    /// <summary>The share of the free room a child takes, against the shares of its neighbors, as <c>flex-grow</c> in CSS. The default is <c>0</c>.</summary>
    public static readonly LayoutProperty<float> Grow = new(0f);

    /// <summary>The share of the missing room a child gives up, weighted by its size, as <c>flex-shrink</c> in CSS. The default is <c>1</c>.</summary>
    public static readonly LayoutProperty<float> Shrink = new(1f);

    /// <summary>The size along the axis a child starts from before it grows or shrinks, as <c>flex-basis</c> in CSS. The default is <see langword="null"/>: its own size, or else the size of its content.</summary>
    public static readonly LayoutProperty<float?> Basis = new(null);

    /// <summary>The room kept around a child, which may be negative. The default is none.</summary>
    public static readonly LayoutProperty<LayoutInsets> Margin = new(default);

    /// <summary>Where a child is placed across its line, as <c>align-self</c> in CSS. The default is <see langword="null"/>: as the <see cref="Alignment"/> of the layout says.</summary>
    public static readonly LayoutProperty<LayoutAlignment?> SelfAlignment = new(null);

    /// <summary>The smallest width of a child. The default is <see langword="null"/>: none across a column, and the width of its content along a row, as <c>min-width: auto</c> in CSS.</summary>
    public static readonly LayoutProperty<float?> MinWidth = new(null);

    /// <summary>The smallest height of a child. The default is <see langword="null"/>: none across a row, and the height of its content along a column, as <c>min-height: auto</c> in CSS.</summary>
    public static readonly LayoutProperty<float?> MinHeight = new(null);

    /// <summary>The largest width of a child, which a larger smallest width overrules. The default is <see langword="null"/>: no limit.</summary>
    public static readonly LayoutProperty<float?> MaxWidth = new(null);

    /// <summary>The largest height of a child, which a larger smallest height overrules. The default is <see langword="null"/>: no limit.</summary>
    public static readonly LayoutProperty<float?> MaxHeight = new(null);

    /// <summary>What the layouts that are running on this thread keep about their children, those of a parent below those of its children.</summary>
    [ThreadStatic]
    private static Item[]? _items;

    /// <summary>The number of items taken from <see cref="_items"/>.</summary>
    [ThreadStatic]
    private static int _taken;

    /// <summary>Gets the axis the lines run along: <see cref="LayoutAxis.Horizontal"/> for rows and <see cref="LayoutAxis.Vertical"/> for columns. The default is <see cref="LayoutAxis.Horizontal"/>.</summary>
    public LayoutAxis Axis { get; init; } = LayoutAxis.Horizontal;

    /// <summary>Gets whether a child that does not fit on a line starts a new one. The default is <see langword="false"/>.</summary>
    public bool Wrap { get; init; }

    /// <summary>Gets the room between neighbors from the start toward the end: between the children of a row, or the lines of a wrapping column. The default is <c>0</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a negative, infinite or undefined value.</exception>
    public float ColumnGap
    {
        get;
        init
        {
            ThrowUnlessExtent(value, nameof(value));

            field = value;
        }
    }

    /// <summary>Gets the room between neighbors from the top downwards: between the children of a column, or the lines of a wrapping row. The default is <c>0</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a negative, infinite or undefined value.</exception>
    public float RowGap
    {
        get;
        init
        {
            ThrowUnlessExtent(value, nameof(value));

            field = value;
        }
    }

    /// <summary>Gets the room kept inside the edges of the Element. The default is none.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value of the property is set to a negative, infinite or undefined value.</exception>
    public LayoutInsets Padding
    {
        get;
        init
        {
            ThrowUnlessExtent(value.Start, nameof(value));
            ThrowUnlessExtent(value.Top, nameof(value));
            ThrowUnlessExtent(value.End, nameof(value));
            ThrowUnlessExtent(value.Bottom, nameof(value));

            field = value;
        }
    }

    /// <summary>Gets how the free room along each line is shared out, as <c>justify-content</c> in CSS. The default is <see cref="LayoutDistribution.Start"/>.</summary>
    public LayoutDistribution Justification { get; init; } = LayoutDistribution.Start;

    /// <summary>Gets where each child is placed across its line, as <c>align-items</c> in CSS. The default is <see cref="LayoutAlignment.Stretch"/>.</summary>
    public LayoutAlignment Alignment { get; init; } = LayoutAlignment.Stretch;

    /// <summary>Gets how a wrapping layout shares out the room its lines leave across them, as <c>align-content</c> in CSS. The default is <see cref="LayoutDistribution.Stretch"/>.</summary>
    public LayoutDistribution LineAlignment { get; init; } = LayoutDistribution.Stretch;

    /// <summary>Gets whether the lines are rows.</summary>
    private bool IsRow => Axis == LayoutAxis.Horizontal;

    /// <summary>Gets the room between neighbors on a line.</summary>
    private float MainGap => IsRow ? ColumnGap : RowGap;

    /// <summary>Gets the room between lines.</summary>
    private float CrossGap => IsRow ? RowGap : ColumnGap;

    /// <summary>Gets the padding before the first child of a line.</summary>
    private float MainLead => IsRow ? Padding.Start : Padding.Top;

    /// <summary>Gets the padding before the first line.</summary>
    private float CrossLead => IsRow ? Padding.Top : Padding.Start;

    /// <summary>Gets the padding at both ends of a line.</summary>
    private float MainPadding => IsRow ? Padding.Start + Padding.End : Padding.Top + Padding.Bottom;

    /// <summary>Gets the padding before the first line and after the last.</summary>
    private float CrossPadding => IsRow ? Padding.Top + Padding.Bottom : Padding.Start + Padding.End;

    /// <inheritdoc/>
    public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
    {
        var smallest = new LayoutSize(constraints.MinWidth, constraints.MinHeight);
        var largest = new LayoutSize(constraints.MaxWidth, constraints.MaxHeight);
        var mainMin = Math.Max(Main(smallest) - MainPadding, 0f);
        var mainMax = Math.Max(Main(largest) - MainPadding, 0f);
        var crossMin = Math.Max(Cross(smallest) - CrossPadding, 0f);
        var crossMax = Math.Max(Cross(largest) - CrossPadding, 0f);

        var first = _taken;
        var items = Take(children.Count);
        try
        {
            Prepare(children, items, crossMin, crossMax);
            var main = mainMin == mainMax ? mainMax : Math.Clamp(Whole(ContentMain(children, items)), mainMin, mainMax);
            var cross = FormLines(children, items, main, crossMin, crossMax);

            return Size(main + MainPadding, Math.Clamp(Whole(cross), crossMin, crossMax) + CrossPadding);
        }
        finally
        {
            _taken = first;
        }
    }

    /// <inheritdoc/>
    public void Arrange(LayoutChildren children, LayoutSize size)
    {
        var main = Math.Max(Main(size) - MainPadding, 0f);
        var cross = Math.Max(Cross(size) - CrossPadding, 0f);

        var first = _taken;
        var items = Take(children.Count);
        try
        {
            Prepare(children, items, cross, cross);
            var total = FormLines(children, items, main, cross, cross);
            PlaceAcross(children, items, cross, total);
        }
        finally
        {
            _taken = first;
        }
    }

    /// <inheritdoc/>
    public float MeasureMinimum(LayoutChildren children, LayoutAxis axis, float across)
    {
        if (axis == LayoutAxis.Vertical)
        {
            var width = float.IsPositiveInfinity(across) ? 0f : across;

            return Measure(children, new LayoutConstraints(width, across, 0f, float.PositiveInfinity)).Height;
        }

        var sum = 0f;
        var widest = 0f;
        foreach (var child in children)
        {
            var own = child.OwnSize;
            var width = own.Width > 0f ? own.Width : child.MeasureMinimum(LayoutAxis.Horizontal, own.Height > 0f ? own.Height : float.PositiveInfinity);
            if (IsRow && Extent(child.Get(Basis)) is { } basis)
            {
                if (Factor(child.Get(Grow)) == 0f)
                    width = Math.Min(width, basis);

                if (Factor(child.Get(Shrink)) == 0f)
                    width = Math.Max(width, basis);
            }

            var padding = child.Padding;
            width = Math.Min(width, Extent(child.Get(MaxWidth)) ?? float.PositiveInfinity);
            width = Math.Max(width, Math.Max(Extent(child.Get(MinWidth)) ?? 0f, padding.Start + padding.End));

            var margin = child.Get(Margin);
            width += Offset(margin.Start) + Offset(margin.End);
            sum += width;
            widest = Math.Max(widest, width);
        }

        var content = IsRow && !Wrap ? sum + (ColumnGap * Math.Max(children.Count - 1, 0)) : widest;

        return Math.Max(content, 0f) + Padding.Start + Padding.End;
    }

    /// <summary>Reads what each child asks for, and finds the size it starts from along its line.</summary>
    /// <param name="children">The children.</param>
    /// <param name="items">What is kept about each child.</param>
    /// <param name="crossMin">The smallest room across the lines.</param>
    /// <param name="crossMax">The largest room across the lines, which may be infinite.</param>
    private void Prepare(LayoutChildren children, Span<Item> items, float crossMin, float crossMax)
    {
        var isCrossDefinite = crossMin == crossMax;
        for (var i = 0; i < items.Length; i++)
        {
            var child = children[i];
            ref var item = ref items[i];
            item = default;

            var own = child.OwnSize;
            var margin = child.Get(Margin);
            var padding = child.Padding;
            var horizontal = padding.Start + padding.End;
            var vertical = padding.Top + padding.Bottom;

            item.Grow = Factor(child.Get(Grow));
            item.Shrink = Factor(child.Get(Shrink));
            item.Alignment = child.Get(SelfAlignment) ?? Alignment;
            item.MarginBefore = Offset(IsRow ? margin.Start : margin.Top);
            item.MarginAfter = Offset(IsRow ? margin.End : margin.Bottom);
            item.MarginAbove = Offset(IsRow ? margin.Top : margin.Start);
            item.MarginBelow = Offset(IsRow ? margin.Bottom : margin.End);
            item.OwnMain = Main(own);
            item.OwnCross = Cross(own);
            item.Floor = IsRow ? horizontal : vertical;
            item.CrossMin = Math.Max(Extent(child.Get(IsRow ? MinHeight : MinWidth)) ?? 0f, IsRow ? vertical : horizontal);
            item.CrossMax = Math.Max(Extent(child.Get(IsRow ? MaxHeight : MaxWidth)) ?? float.PositiveInfinity, item.CrossMin);
            item.Max = Extent(child.Get(IsRow ? MaxWidth : MaxHeight)) ?? float.PositiveInfinity;
            item.Content = ContentConstraints(item, crossMax, isCrossDefinite);
            item.WantedMain = float.NaN;

            var basis = Extent(child.Get(Basis));
            item.HasBasis = basis.HasValue;
            var start = basis ?? (item.OwnMain > 0f ? item.OwnMain : MeasureContent(child, ref item));
            item.Base = Math.Max(start, item.Floor);

            var minimum = Extent(child.Get(IsRow ? MinWidth : MinHeight));
            item.Min = Math.Max(minimum ?? 0f, item.Floor);
            item.NeedsAutomaticMinimum = minimum is null;

            // A basis may lie below the content, so only then does the minimum decide where a child starts.
            if (item.HasBasis)
                FindAutomaticMinimum(child, ref item);

            item.Hypothetical = Math.Max(Math.Min(item.Base, item.Max), item.Min);
        }
    }

    /// <summary>Gets the constraints a child is measured with to find the size of its content.</summary>
    /// <param name="item">The child.</param>
    /// <param name="room">The largest room across the lines, which may be infinite.</param>
    /// <param name="isDefinite">Whether the room across the lines is decided.</param>
    /// <returns>Constraints with no limit along the lines.</returns>
    private LayoutConstraints ContentConstraints(in Item item, float room, bool isDefinite)
    {
        var smallest = item.CrossMin;
        var largest = item.CrossMax;
        if (item.OwnCross > 0f)
        {
            smallest = largest = Math.Clamp(item.OwnCross, item.CrossMin, item.CrossMax);
        }
        else if (!IsRow)
        {
            // The height of content depends on its width, so a column decides the width first.
            var available = Math.Clamp(Math.Max(room - item.MarginAbove - item.MarginBelow, 0f), item.CrossMin, item.CrossMax);
            largest = available;
            if (item.Alignment == LayoutAlignment.Stretch && !Wrap && isDefinite)
                smallest = available;
        }

        return IsRow
            ? new LayoutConstraints(0f, float.PositiveInfinity, smallest, largest)
            : new LayoutConstraints(smallest, largest, 0f, float.PositiveInfinity);
    }

    /// <summary>Gets the size of the content of a child along its line, measuring it once for each pass.</summary>
    /// <param name="child">The child.</param>
    /// <param name="item">What is kept about it.</param>
    /// <returns>The size.</returns>
    private float MeasureContent(LayoutChild child, ref Item item)
    {
        if (float.IsNaN(item.WantedMain))
        {
            var wanted = child.Measure(item.Content);
            item.WantedMain = Main(wanted);
            item.WantedCross = Cross(wanted);
        }

        return item.WantedMain;
    }

    /// <summary>Keeps a child that set no minimum along its line from shrinking below its content.</summary>
    /// <param name="child">The child.</param>
    /// <param name="item">What is kept about it.</param>
    private void FindAutomaticMinimum(LayoutChild child, ref Item item)
    {
        if (!item.NeedsAutomaticMinimum)
            return;

        item.NeedsAutomaticMinimum = false;
        float content;
        if (IsRow)
        {
            content = child.MeasureMinimum(LayoutAxis.Horizontal, item.OwnCross > 0f ? item.Content.MaxHeight : float.PositiveInfinity);
        }
        else if (!item.HasBasis && item.OwnMain == 0f)
        {
            content = item.Base;
        }
        else
        {
            var width = item.Content.MinWidth;
            if (width != item.Content.MaxWidth)
            {
                MeasureContent(child, ref item);
                width = item.WantedCross;
            }

            content = child.MeasureMinimum(LayoutAxis.Vertical, width);
        }

        if (item.OwnMain > 0f)
            content = Math.Min(content, item.OwnMain);

        item.Min = Math.Max(Math.Min(content, item.Max), item.Floor);
    }

    /// <summary>Gets the room the children want along a line, for a layout whose size is not decided there.</summary>
    /// <param name="children">The children.</param>
    /// <param name="items">What is kept about each child.</param>
    /// <returns>The room, without padding.</returns>
    private float ContentMain(LayoutChildren children, Span<Item> items)
    {
        var sum = MainGap * Math.Max(items.Length - 1, 0);
        for (var i = 0; i < items.Length; i++)
        {
            ref var item = ref items[i];
            var size = item.Hypothetical;

            // As browsers do, a row counts the content of a child with a basis, as far as it can grow or shrink to it.
            if (IsRow && item.HasBasis)
            {
                size = item.OwnMain > 0f ? item.OwnMain : MeasureContent(children[i], ref item);
                if (item.Grow == 0f)
                    size = Math.Min(size, item.Base);

                if (item.Shrink == 0f)
                    size = Math.Max(size, item.Base);

                size = Math.Max(Math.Min(size, item.Max), item.Min);
            }

            sum += size + item.MarginBefore + item.MarginAfter;
        }

        return sum;
    }

    /// <summary>Splits the children into lines, sizes each child along its line, and finds how far each line reaches across.</summary>
    /// <param name="children">The children.</param>
    /// <param name="items">What is kept about each child.</param>
    /// <param name="main">The room along a line.</param>
    /// <param name="crossMin">The smallest room across the lines.</param>
    /// <param name="crossMax">The largest room across the lines, which may be infinite.</param>
    /// <returns>The room the lines and the gaps between them take across.</returns>
    private float FormLines(LayoutChildren children, Span<Item> items, float main, float crossMin, float crossMax)
    {
        var total = 0f;
        var next = 0;
        for (var first = 0; first < items.Length; first = next)
        {
            var used = 0f;
            for (next = first; next < items.Length; next++)
            {
                var reach = used + (next > first ? MainGap : 0f) + items[next].Hypothetical + items[next].MarginBefore + items[next].MarginAfter;
                if (Wrap && next > first && reach > main + Tolerance)
                    break;

                used = reach;
            }

            var line = items[first..next];
            Flex(children, first, line, main);

            float cross;
            if (!Wrap && crossMin == crossMax)
            {
                cross = crossMax;
            }
            else
            {
                cross = 0f;
                for (var i = 0; i < line.Length; i++)
                    cross = Math.Max(cross, MeasureCross(children[first + i], ref line[i]) + line[i].MarginAbove + line[i].MarginBelow);

                if (!Wrap)
                    cross = Math.Clamp(cross, crossMin, crossMax);
            }

            line[0].LineLength = line.Length;
            line[0].LineCross = cross;
            total += cross + (first > 0 ? CrossGap : 0f);
        }

        return total;
    }

    /// <summary>Shares the free or missing room of a line among its children, as CSS resolves flexible lengths.</summary>
    /// <param name="children">The children.</param>
    /// <param name="first">The index of the first child of the line.</param>
    /// <param name="line">What is kept about the children of the line.</param>
    /// <param name="main">The room along the line.</param>
    private void Flex(LayoutChildren children, int first, Span<Item> line, float main)
    {
        var room = main - (MainGap * (line.Length - 1));
        var wanted = 0f;
        foreach (ref readonly var item in line)
            wanted += item.Hypothetical + item.MarginBefore + item.MarginAfter;

        var grows = wanted < room;
        var initial = room;
        for (var i = 0; i < line.Length; i++)
        {
            ref var item = ref line[i];
            var factor = grows ? item.Grow : item.Shrink;
            item.IsFrozen = factor == 0f || (grows ? item.Base > item.Hypothetical : item.Base < item.Hypothetical);
            item.Size = item.IsFrozen ? item.Hypothetical : item.Base;
            initial -= item.Size + item.MarginBefore + item.MarginAfter;

            // Content is measured for a minimum only when a child may shrink, as a growing child never reaches it.
            if (!grows && !item.IsFrozen)
                FindAutomaticMinimum(children[first + i], ref item);
        }

        while (true)
        {
            var remaining = room;
            var factors = 0f;
            var weights = 0f;
            var flexible = 0;
            foreach (ref readonly var item in line)
            {
                remaining -= (item.IsFrozen ? item.Size : item.Base) + item.MarginBefore + item.MarginAfter;
                if (item.IsFrozen)
                    continue;

                flexible++;
                factors += grows ? item.Grow : item.Shrink;
                weights += item.Shrink * (item.Base - item.Floor);
            }

            if (flexible == 0)
                break;

            if (factors < 1f && MathF.Abs(initial * factors) < MathF.Abs(remaining))
                remaining = initial * factors;

            var violation = 0f;
            foreach (ref var item in line)
            {
                if (item.IsFrozen)
                    continue;

                var size = item.Base;
                if (grows && remaining > 0f)
                    size += remaining * (item.Grow / factors);
                else if (!grows && remaining < 0f && weights > 0f)
                    size += remaining * (item.Shrink * (item.Base - item.Floor) / weights);

                item.Size = Math.Max(Math.Min(size, item.Max), item.Min);
                item.Violation = item.Size - size;
                violation += item.Violation;
            }

            foreach (ref var item in line)
                item.IsFrozen |= violation == 0f || (violation > 0f ? item.Violation > 0f : item.Violation < 0f);
        }

        PlaceAlong(line, main);
    }

    /// <summary>Places the children of a line along it, with their edges on whole pixels.</summary>
    /// <param name="line">What is kept about the children of the line, whose sizes are decided.</param>
    /// <param name="main">The room along the line.</param>
    private void PlaceAlong(Span<Item> line, float main)
    {
        var free = main - (MainGap * (line.Length - 1));
        foreach (ref readonly var item in line)
            free -= item.Size + item.MarginBefore + item.MarginAfter;

        var (along, between) = Distribute(Justification, free, line.Length);
        along += MainLead;
        foreach (ref var item in line)
        {
            along += item.MarginBefore;

            // Rounding each edge, rather than each size, keeps neighbors that touch touching. It comes before anything
            // is measured across the line, so content is measured in the very size it is then placed in.
            var from = Snap(along);
            var to = Snap(along + item.Size);
            along += item.Size + item.MarginAfter + MainGap + between;
            item.Position = from;
            item.Size = to - from;
        }
    }

    /// <summary>Gets the size a child wants across its line, once its size along the line is decided.</summary>
    /// <param name="child">The child.</param>
    /// <param name="item">What is kept about it.</param>
    /// <returns>The size.</returns>
    private float MeasureCross(LayoutChild child, ref Item item)
    {
        float size;
        if (item.OwnCross > 0f)
        {
            size = item.OwnCross;
        }
        else if (!IsRow || (!item.HasBasis && item.Size == item.WantedMain))
        {
            MeasureContent(child, ref item);
            size = item.WantedCross;
        }
        else
        {
            size = child.Measure(new LayoutConstraints(item.Size, item.Size, item.CrossMin, item.CrossMax)).Height;
        }

        return Math.Clamp(size, item.CrossMin, item.CrossMax);
    }

    /// <summary>Places the lines and the children of each across them, and arranges every child.</summary>
    /// <param name="children">The children.</param>
    /// <param name="items">What is kept about each child.</param>
    /// <param name="cross">The room across the lines.</param>
    /// <param name="total">The room the lines and the gaps between them take across.</param>
    private void PlaceAcross(LayoutChildren children, Span<Item> items, float cross, float total)
    {
        var lines = 0;
        for (var first = 0; first < items.Length; first += items[first].LineLength)
            lines++;

        var free = Wrap ? cross - total : 0f;
        var stretch = LineAlignment == LayoutDistribution.Stretch && free > 0f ? free / lines : 0f;
        var (across, apart) = Wrap ? Distribute(LineAlignment, free, lines) : default;

        for (var first = 0; first < items.Length;)
        {
            var line = items.Slice(first, items[first].LineLength);
            var extent = line[0].LineCross + stretch;

            for (var i = 0; i < line.Length; i++)
            {
                ref var item = ref line[i];
                var child = children[first + i];
                var margins = item.MarginAbove + item.MarginBelow;

                var stretches = item.Alignment == LayoutAlignment.Stretch && item.OwnCross == 0f;
                var size = stretches ? Math.Clamp(Math.Max(extent - margins, 0f), item.CrossMin, item.CrossMax) : MeasureCross(child, ref item);
                var offset = item.Alignment switch
                {
                    LayoutAlignment.Center => (extent - size - margins) / 2f,
                    LayoutAlignment.End => extent - size - margins,
                    _ => 0f,
                };

                var from = CrossLead + across + offset + item.MarginAbove;
                var above = Snap(from);
                var breadth = Snap(from + size) - above;
                child.Arrange(IsRow ? new LayoutRect(item.Position, above, item.Size, breadth) : new LayoutRect(above, item.Position, breadth, item.Size));
            }

            across += extent + CrossGap + apart;
            first += line.Length;
        }
    }

    /// <summary>Gets the extent of a size along the lines.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The extent.</returns>
    private float Main(LayoutSize size) => IsRow ? size.Width : size.Height;

    /// <summary>Gets the extent of a size across the lines.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The extent.</returns>
    private float Cross(LayoutSize size) => IsRow ? size.Height : size.Width;

    /// <summary>Gets a size from its extents.</summary>
    /// <param name="main">The extent along the lines.</param>
    /// <param name="cross">The extent across them.</param>
    /// <returns>The size.</returns>
    private LayoutSize Size(float main, float cross) => IsRow ? new(main, cross) : new(cross, main);

    /// <summary>Shares out free room before and between items.</summary>
    /// <param name="distribution">How to share it.</param>
    /// <param name="free">The room, which is negative when the items overflow.</param>
    /// <param name="count">The number of items.</param>
    /// <returns>The room before the first item, and the room added between neighbors.</returns>
    private static (float Before, float Between) Distribute(LayoutDistribution distribution, float free, int count) => distribution switch
    {
        LayoutDistribution.End => (free, 0f),
        LayoutDistribution.Center => (free / 2f, 0f),
        LayoutDistribution.SpaceBetween when free > 0f && count > 1 => (0f, free / (count - 1)),
        LayoutDistribution.SpaceAround when free > 0f => (free / count / 2f, free / count),
        LayoutDistribution.SpaceEvenly when free > 0f => (free / (count + 1), free / (count + 1)),
        _ => (0f, 0f),
    };

    /// <summary>Takes room to keep what a pass needs about each child, which allocates only while the largest tree seen grows.</summary>
    /// <param name="count">The number of children.</param>
    /// <returns>The room.</returns>
    private static Span<Item> Take(int count)
    {
        var first = _taken;
        var end = first + count;
        if (_items is null || _items.Length < end)
        {
            // The layouts below on the stack keep the room they have in the old array, which nothing else writes to.
            _items = new Item[Math.Max(end, Math.Max(64, 2 * (_items?.Length ?? 0)))];
        }

        _taken = end;

        return _items.AsSpan(first, count);
    }

    /// <summary>Gets a grow or shrink factor a child can have.</summary>
    /// <param name="value">The value the child set.</param>
    /// <returns>The value, or <c>0</c> for one that is negative or not finite.</returns>
    private static float Factor(float value) => value > 0f && float.IsFinite(value) ? value : 0f;

    /// <summary>Gets a size a child can ask for.</summary>
    /// <param name="value">The value the child set.</param>
    /// <returns>The value, or <see langword="null"/> for none and for one that is negative or not finite.</returns>
    private static float? Extent(float? value) => value is { } size && size >= 0f && float.IsFinite(size) ? size : null;

    /// <summary>Gets a margin a child can have.</summary>
    /// <param name="value">The value the child set.</param>
    /// <returns>The value, or <c>0</c> for one that is not finite.</returns>
    private static float Offset(float value) => float.IsFinite(value) ? value : 0f;

    /// <summary>Gets the whole pixel nearest to an edge.</summary>
    /// <param name="edge">The edge.</param>
    /// <returns>The pixel, upwards from halfway.</returns>
    private static float Snap(float edge) => MathF.Floor(edge + 0.5f);

    /// <summary>Rounds a size taken from content up to whole pixels, so the content still fits once its edges are rounded.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The whole size.</returns>
    private static float Whole(float size) => Math.Max(MathF.Ceiling(size - Tolerance), 0f);

    /// <summary>Throws unless a number can be a gap or a padding.</summary>
    /// <param name="value">The number.</param>
    /// <param name="name">The name of the parameter that gave it.</param>
    /// <exception cref="ArgumentOutOfRangeException">The number is negative, infinite or undefined.</exception>
    private static void ThrowUnlessExtent(float value, string name)
    {
        if (!(value >= 0f) || float.IsPositiveInfinity(value))
            throw new ArgumentOutOfRangeException(name, value, "The room must be zero or more.");
    }

    /// <summary>What one pass keeps about one child.</summary>
    private struct Item
    {
        /// <summary>The grow factor.</summary>
        public float Grow;

        /// <summary>The shrink factor.</summary>
        public float Shrink;

        /// <summary>The margin before the child along its line.</summary>
        public float MarginBefore;

        /// <summary>The margin after the child along its line.</summary>
        public float MarginAfter;

        /// <summary>The margin before the child across its line.</summary>
        public float MarginAbove;

        /// <summary>The margin after the child across its line.</summary>
        public float MarginBelow;

        /// <summary>The size the app gave the child along its line, or <c>0</c>.</summary>
        public float OwnMain;

        /// <summary>The size the app gave the child across its line, or <c>0</c>.</summary>
        public float OwnCross;

        /// <summary>The padding of the child along its line, below which it never gets.</summary>
        public float Floor;

        /// <summary>The smallest size along the line.</summary>
        public float Min;

        /// <summary>The largest size along the line.</summary>
        public float Max;

        /// <summary>The smallest size across the line.</summary>
        public float CrossMin;

        /// <summary>The largest size across the line.</summary>
        public float CrossMax;

        /// <summary>The size the child starts from along its line.</summary>
        public float Base;

        /// <summary>The size it starts from, brought within its limits.</summary>
        public float Hypothetical;

        /// <summary>The size it ends up with along its line.</summary>
        public float Size;

        /// <summary>Where it starts along its line, from the start edge of the Element.</summary>
        public float Position;

        /// <summary>How far the limits moved the size in the latest round of sharing.</summary>
        public float Violation;

        /// <summary>The size of its content along the line, or undefined while it was not measured.</summary>
        public float WantedMain;

        /// <summary>The size of its content across the line.</summary>
        public float WantedCross;

        /// <summary>The constraints its content is measured with.</summary>
        public LayoutConstraints Content;

        /// <summary>Where it goes across its line.</summary>
        public LayoutAlignment Alignment;

        /// <summary>Whether it has a basis.</summary>
        public bool HasBasis;

        /// <summary>Whether its minimum along the line is still to be taken from its content.</summary>
        public bool NeedsAutomaticMinimum;

        /// <summary>Whether its size along the line is final.</summary>
        public bool IsFrozen;

        /// <summary>The number of children of the line, kept on the first of them.</summary>
        public int LineLength;

        /// <summary>The room the line takes across, kept on its first child.</summary>
        public float LineCross;
    }
}
