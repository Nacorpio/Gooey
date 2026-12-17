using Gooey.Commands;

namespace Gooey.Components;

/// <summary>A Command and its arguments, which a Component runs through the Command registry when the user invokes it (ADR-0010).</summary>
/// <remarks>
/// <para>
/// A Button's <see cref="ButtonProps.OnInvoke"/> is one of these, so the Button, its Key Binding, the Command Palette and
/// an Agent run the same handler. It names the Command and does not hold its handler: the registry of the window the
/// Component is mounted in finds it when the Command runs.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var save = CommandInvocation.Of&lt;SaveDocument&gt;();
/// var send = new CommandInvocation("message.send", new(new Dictionary&lt;string, object?&gt; { ["Text"] = "Hello" }));
/// </code>
/// </example>
/// <param name="Name">The stable name of the Command, such as <c>message.send</c>.</param>
/// <param name="Arguments">The arguments, or <see langword="null"/> for none.</param>
public sealed record CommandInvocation(string Name, CommandArguments? Arguments = null)
{
    /// <summary>Creates the invocation of a Command declared as a record.</summary>
    /// <typeparam name="TCommand">The Command record.</typeparam>
    /// <param name="arguments">The arguments, or <see langword="null"/> for none.</param>
    /// <returns>The invocation, named as the Command is.</returns>
    public static CommandInvocation Of<TCommand>(CommandArguments? arguments = null)
        where TCommand : ICommand<TCommand> => new(TCommand.Descriptor.Name, arguments);

    /// <summary>Runs the Command in a registry.</summary>
    /// <param name="registry">The registry, such as the one in the Environment of the window.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">No Command with the name is registered, or the arguments do not fit it.</exception>
    public void Invoke(CommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        registry.Invoke(Name, Arguments ?? CommandArguments.Empty);
    }
}
