namespace Gooey.Input;

/// <summary>Handles a move of focus in a window. It is a delegate with a struct argument, so raising it allocates nothing.</summary>
/// <param name="window">The window.</param>
/// <param name="change">What moved.</param>
public delegate void FocusChangedHandler(Window window, in FocusChange change);
