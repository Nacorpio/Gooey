using System.Runtime.ExceptionServices;

namespace Gooey;

/// <content>Layout.</content>
public sealed partial class Window
{
    /// <summary>Whether a layout pass is running, during which the window must not change.</summary>
    private bool _isLayingOut;

    /// <summary>Whether a virtualized Element is building the child of an item during a layout pass, which is the framework's own change to its subtree.</summary>
    private bool _isRealizing;

    /// <summary>Lets the framework change the subtree of a virtualized Element while its layout runs.</summary>
    /// <returns>What <see cref="_isRealizing"/> was, to give back to <see cref="EndRealizing"/>.</returns>
    internal bool BeginRealizing()
    {
        var was = _isRealizing;
        _isRealizing = true;

        return was;
    }

    /// <summary>Ends what <see cref="BeginRealizing"/> began.</summary>
    /// <param name="was">What <see cref="BeginRealizing"/> returned.</param>
    internal void EndRealizing(bool was) => _isRealizing = was;

    /// <summary>Gets or sets the layout of the window, which places the children of the window in its client area. The default is <see langword="null"/>: they stay where they are put.</summary>
    /// <remarks>
    /// <para>The layout arranges its children in the size of the window, and again after each resize. See <see cref="Element.Layout"/>.</para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// window.Layout = new StackLayout();
    /// window.AddBox(new Rect(0f, 0f, 0f, 48f), Color.Black); // A bar as wide as the window, however it is resized.
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread, or while a layout runs.</exception>
    public ILayout? Layout
    {
        get => Elements.Layout(ElementId.Root);
        set => SetLayout(ElementId.Root, value);
    }

    /// <summary>Gets or sets which side of the screen the start of a line is on in the window. The default is <see cref="FlowDirection.Inherited"/>, which for a window is <see cref="FlowDirection.Standard"/>.</summary>
    /// <remarks><para>Every Element inherits it until one gives another direction. See <see cref="Element.FlowDirection"/>.</para></remarks>
    /// <example>
    /// <code language="csharp">
    /// window.FlowDirection = FlowDirection.Mirrored; // For an app shown in Arabic or Hebrew.
    /// </code>
    /// </example>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a value that is not defined.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread, or while a layout runs.</exception>
    public FlowDirection FlowDirection
    {
        get => Elements.Flow(ElementId.Root);
        set => SetElementFlowDirection(ElementId.Root, value);
    }

    /// <summary>Gives an Element a flow direction, and presents a frame if a layout places its children differently for it.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="direction">The direction.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="direction"/> is not defined.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetElementFlowDirection(ElementId id, FlowDirection direction)
    {
        if (direction is < FlowDirection.Inherited or > FlowDirection.Mirrored)
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "The flow direction is not defined.");

        VerifyUiThread();

        if (Elements.SetFlow(id, direction))
            RequestFrame();
    }

    /// <summary>Changes the layout of an Element, and presents a frame if it is another layout.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="layout">The layout, or <see langword="null"/> for none.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetLayout(ElementId id, ILayout? layout)
    {
        VerifyUiThread();

        if (Elements.SetLayout(id, layout))
            RequestFrame();
    }

    /// <summary>Changes how an Element is positioned, and presents a frame if it is another way.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="positioning">The positioning.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="positioning"/> is not defined.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetElementPositioning(ElementId id, Positioning positioning)
    {
        if (positioning is < Positioning.Static or > Positioning.Sticky)
            throw new ArgumentOutOfRangeException(nameof(positioning), positioning, "The positioning is not defined.");

        VerifyUiThread();

        if (Elements.SetPositioning(id, positioning))
            RequestFrame();
    }

    /// <summary>Changes the offsets of an Element, and presents a frame if they matter to where it is.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="offsets">The offsets.</param>
    /// <exception cref="ArgumentOutOfRangeException">An offset is infinite or not a number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetElementOffsets(ElementId id, PositionOffsets offsets)
    {
        VerifyOffset(offsets.Start);
        VerifyOffset(offsets.Top);
        VerifyOffset(offsets.End);
        VerifyOffset(offsets.Bottom);
        VerifyUiThread();

        if (Elements.SetOffsets(id, offsets))
            RequestFrame();
    }

    /// <summary>Changes the z-index of an Element, and presents a frame if it is another.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="zIndex">The z-index, or <see langword="null"/> for none.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetElementZIndex(ElementId id, int? zIndex)
    {
        VerifyUiThread();

        if (Elements.SetZIndex(id, zIndex))
            RequestFrame();
    }

    /// <summary>Changes what an Element does with content outside its rectangle, and presents a frame if it is another.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="overflow">The overflow.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="overflow"/> is not defined.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetElementOverflow(ElementId id, Overflow overflow)
    {
        if (overflow is < Overflow.Visible or > Overflow.Scroll)
            throw new ArgumentOutOfRangeException(nameof(overflow), overflow, "The overflow is not defined.");

        VerifyUiThread();

        if (!Elements.SetOverflow(id, overflow))
            return;

        UpdateWheelScroller(id, overflow);
        ReserveDrawLists();
        RequestFrame();
    }

    /// <summary>Changes the scroll offset of an Element, and presents a frame if it is another.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="offset">The offset.</param>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate of <paramref name="offset"/> is infinite or not a number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetElementScrollOffset(ElementId id, Point offset)
    {
        VerifyOffset(offset.X);
        VerifyOffset(offset.Y);
        VerifyUiThread();

        if (Elements.SetScrollOffset(id, offset))
            RequestFrame();
    }

    /// <summary>Gets the scroll offset of an Element, laying out first if a change waits for that.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The offset, kept inside the content.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the method is called from a thread other than the UI thread.</exception>
    internal Point GetScrollOffset(ElementId id)
    {
        Elements.VerifyAlive(id);
        UpdateLayout();

        return Elements.GetScrollOffset(id);
    }

    /// <summary>Gets the size of the content of an Element, laying out first if a change waits for that.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The size.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the method is called from a thread other than the UI thread.</exception>
    internal LayoutSize GetContentSize(ElementId id)
    {
        Elements.VerifyAlive(id);
        UpdateLayout();

        return Elements.GetContentSize(id);
    }

    /// <summary>Throws unless an offset is a number a position can have.</summary>
    /// <param name="offset">The offset, or <see langword="null"/> for none.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="offset"/> is infinite or not a number.</exception>
    private static void VerifyOffset(float? offset)
    {
        if (offset is { } value && !float.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(offset), value, "An offset must be a finite number.");
    }

    /// <summary>Has the layout of an Element asked again, and presents a frame.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void InvalidateElementLayout(ElementId id)
    {
        VerifyUiThread();

        if (Elements.InvalidateLayout(id))
            RequestFrame();
    }

    /// <summary>Changes a layout value of an Element, and presents a frame if it is new and a layout reads it.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="id">The Element.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetElementLayoutValue<T>(ElementId id, LayoutProperty<T> property, T value)
    {
        VerifyUiThread();

        if (Elements.SetLayoutValue(id, property, value))
            RequestFrame();
    }

    /// <summary>Changes the rectangle the app gives an Element, and presents a frame if it is another rectangle.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="bounds">The rectangle.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetGivenBounds(ElementId id, Rect bounds)
    {
        VerifyUiThread();

        if (Elements.SetGiven(id, bounds))
            Changed(id, InvalidationReason.ElementChanged);
    }

    /// <summary>Changes the position the app gives an Element, and presents a frame if it is another position.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="position">The position.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetGivenPosition(ElementId id, Point position) => SetGivenBounds(id, Elements.Given(id) with { X = position.X, Y = position.Y });

    /// <summary>Gets where an Element is and how large it is, laying out first if a change waits for that.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The rectangle, from the top-left corner of its parent.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the method is called from a thread other than the UI thread.</exception>
    internal Rect GetLayoutBounds(ElementId id)
    {
        Elements.VerifyAlive(id);
        UpdateLayout();

        return Elements.Bounds(id);
    }

    /// <summary>Gets where an Element is within the window, laying out first if a change waits for that.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The position, from the top-left corner of the client area.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the method is called from a thread other than the UI thread.</exception>
    internal Point GetWindowPosition(ElementId id)
    {
        Elements.VerifyAlive(id);
        UpdateLayout();

        return Elements.WindowPosition(id);
    }

    /// <summary>Runs the layout that changes wait for, so what is read next is where the next frame draws it.</summary>
    /// <exception cref="InvalidOperationException">A change waits for layout and the method is called from a thread other than the UI thread.</exception>
    private void UpdateLayout()
    {
        // A layout reads what the pass it is part of has placed so far.
        if (_isLayingOut || !Elements.IsLayoutPending)
            return;

        VerifyUiThread();
        Elements.ShapeChangedTexts(_shaper);
        LayOut();
    }

    /// <summary>Arranges what was invalidated, while the window refuses changes.</summary>
    private void LayOut()
    {
        _isLayingOut = true;
        try
        {
            Elements.LayOut(_shaper);
        }
        finally
        {
            _isLayingOut = false;
        }
    }

    /// <summary>Lays out for the frame being built, keeping what a layout threw until the frame has been handed over.</summary>
    /// <returns>The failure, or <see langword="null"/>.</returns>
    private ExceptionDispatchInfo? TryLayOut()
    {
        try
        {
            LayOut();

            return null;
        }
        catch (Exception exception)
        {
            return ExceptionDispatchInfo.Capture(exception);
        }
    }
}
