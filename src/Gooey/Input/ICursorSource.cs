namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that says which cursor the mouse shows over its Element.</summary>
/// <remarks>
/// <para>
/// When the Elements under the mouse change, the window asks the Behaviors of the innermost Element first, then those of
/// its ancestors, and shows the cursor of the first one that implements this interface. The question is asked when the
/// pointer enters or leaves an Element, never per frame. <see cref="CursorBehavior"/> is the built-in implementation, and
/// an app implements the interface to choose the cursor from its own state, for example a resize handle that is disabled.
/// </para>
/// </remarks>
public interface ICursorSource
{
    /// <summary>Gets the shape of the cursor while the mouse is over the Element.</summary>
    public CursorShape Cursor { get; }
}
