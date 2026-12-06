using System.Runtime.ExceptionServices;

namespace Gooey;

/// <content>Layout.</content>
public sealed partial class Window
{
    /// <summary>Whether a layout pass is running, during which the window must not change.</summary>
    private bool _isLayingOut;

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

    /// <summary>Gets or sets the direction the lines of the window flow in, which decides where layouts put the start. The default is <see cref="Gooey.FlowDirection.Inherit"/>, which flows from left to right.</summary>
    /// <remarks>
    /// <para>The direction applies to every Element of the window that sets none of its own. See <see cref="Element.FlowDirection"/>.</para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// window.Layout = new FlexLayout { Gap = 8f };
    /// window.FlowDirection = FlowDirection.Rtl; // The app mirrors for Arabic and Hebrew.
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread, or while a layout runs.</exception>
    public FlowDirection FlowDirection
    {
        get => Elements.Flow(ElementId.Root);
        set => SetFlowDirection(ElementId.Root, value);
    }

    /// <summary>Changes the flow direction of an Element, and presents a frame if it is another one.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="flow">The flow direction.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    internal void SetFlowDirection(ElementId id, FlowDirection flow)
    {
        VerifyUiThread();

        if (Elements.SetFlow(id, flow))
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
            Elements.LayOut();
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
