namespace Gooey;

/// <summary>Ends the attachment of a Behavior when the Component that attached it is unmounted.</summary>
/// <param name="window">The window.</param>
/// <param name="element">The Element.</param>
/// <param name="behavior">The Behavior.</param>
internal sealed class BehaviorAttachment(Window window, ElementId element, Input.Behavior behavior) : IDisposable
{
    /// <inheritdoc/>
    public void Dispose() => window.Elements.RemoveBehavior(element, behavior);
}
