using Gooey.Input;

namespace Gooey;

public sealed partial class Window
{
    /// <summary>Finds the first Behavior of a type attached to an Element.</summary>
    /// <typeparam name="T">The type of the Behavior.</typeparam>
    /// <param name="id">The Element.</param>
    /// <returns>The Behavior, or <see langword="null"/> when the Element has none of that type.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    internal T? FindBehavior<T>(ElementId id)
        where T : Behavior
    {
        Elements.VerifyAlive(id);
        if (Elements.HandlersOf(id) is not { } handlers)
            return null;

        foreach (var behavior in handlers.Behaviors)
        {
            if (behavior is T found)
                return found;
        }

        return null;
    }

    /// <summary>Scrolls an Element by a distance, laying out first if a change waits for that, and presents a frame if it moved.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="delta">The distance along the flow and down, in physical pixels.</param>
    /// <returns><see langword="true"/> when the Element scrolled, and <see langword="false"/> when it is at the end of its range that way or does not scroll.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal bool ScrollElementBy(ElementId id, Point delta)
    {
        VerifyUiThread();
        Elements.VerifyAlive(id);
        UpdateLayout();

        if (!Elements.TryScrollBy(id, delta))
            return false;

        RequestFrame();

        return true;
    }

    /// <summary>Gives an Element that scrolls the built-in wheel Behavior, and takes it from one that does not.</summary>
    /// <param name="id">The Element, whose overflow just changed.</param>
    /// <param name="overflow">The new overflow.</param>
    private void UpdateWheelScroller(ElementId id, Overflow overflow)
    {
        var existing = FindBehavior<WheelScrollBehavior>(id);
        if (overflow == Overflow.Scroll)
        {
            if (existing is null)
                Elements.AddBehavior(id, new WheelScrollBehavior());
        }
        else if (existing is not null)
        {
            Elements.RemoveBehavior(id, existing);
        }
    }

    /// <summary>Handles a wheel report: it goes to the topmost Element under the pointer, or to the root over empty area.</summary>
    /// <param name="input">The Input Event that holds the report.</param>
    /// <param name="wheel">The report.</param>
    private void OnWheel(in InputEvent input, in WheelInput wheel) => Dispatch(input, Elements.TryHitTest(wheel.Position, out var id) ? id : ElementId.Root);
}
