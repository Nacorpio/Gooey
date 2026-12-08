namespace Gooey.Commands;

/// <summary>Handles a Command that a Key Binding invoked and that did not run to the end.</summary>
/// <param name="window">The window that took the key.</param>
/// <param name="failure">What failed.</param>
public delegate void CommandFailedHandler(Window window, in CommandFailure failure);
