using Gooey.Commands;

namespace Gooey.Input;

/// <summary>The built-in <see cref="Behavior"/> that scrolls an Element with <see cref="Overflow.Scroll"/> when the wheel turns over it or over what it holds, or a touch pan moves.</summary>
/// <remarks>
/// <para>
/// Setting <see cref="Element.Overflow"/> to <see cref="Overflow.Scroll"/> attaches one, and leaving
/// <see cref="Overflow.Scroll"/> detaches it. It sees a <see cref="WheelInput"/> on the way up from the Element under the
/// pointer, so the nearest scrolling ancestor goes first. When it can scroll along an axis the event asks for, it scrolls
/// as far as the content allows and handles the event. At the end of its range it lets the event bubble on, so the next
/// scrolling ancestor scrolls: this is scroll chaining, as in a list inside a list.
/// </para>
/// <para>
/// Shift turns a vertical distance into a horizontal one, and an event with Ctrl down is left to other Behaviors, which
/// zoom. To scroll differently, remove this Behavior with <see cref="Element.RemoveBehavior"/> and add another, or
/// intercept <see cref="WheelInput"/> with <see cref="Element.Intercept{TInput}"/> and handle it.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var list = window.AddBox(new Rect(0f, 0f, 200f, 300f), Color.White);
/// list.Overflow = Overflow.Scroll; // Attaches a WheelScrollBehavior.
///
/// // An app that scrolls by whole rows replaces it.
/// list.RemoveBehavior(list.FindBehavior&lt;WheelScrollBehavior&gt;()!);
/// list.AddBehavior(new SnapScrollBehavior());
/// </code>
/// </example>
public sealed class WheelScrollBehavior : Behavior
{
    /// <summary>Creates a Behavior that scrolls the Element it is attached to.</summary>
    public WheelScrollBehavior()
    {
    }

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
        if (!input.TryGetValue(out WheelInput wheel) || (wheel.Modifiers & KeyModifiers.Ctrl) != 0)
            return;

        var delta = wheel.DeltaX == 0f && (wheel.Modifiers & KeyModifiers.Shift) != 0 ? new Point(wheel.DeltaY, 0f) : new Point(wheel.DeltaX, wheel.DeltaY);
        if (context.ScrollBy(Owner, delta))
            context.Handle();
    }
}
