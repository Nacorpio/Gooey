namespace Gooey.Commands;

/// <summary>A Command that a Key Binding invoked and that did not run to the end.</summary>
/// <remarks>
/// <para>The window reports it through <see cref="Window.CommandFailed"/> instead of throwing it into input handling, so a broken binding or handler cannot stop the keyboard.</para>
/// </remarks>
/// <param name="Binding">The Key Binding that was pressed.</param>
/// <param name="Kind">Why the Command did not run to the end.</param>
/// <param name="Exception">What was thrown, or <see langword="null"/> for <see cref="CommandFailureKind.UnknownCommand"/>.</param>
public readonly record struct CommandFailure(KeyBinding Binding, CommandFailureKind Kind, Exception? Exception);
