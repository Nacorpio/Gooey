using System.Diagnostics.CodeAnalysis;

namespace Gooey.Commands;

/// <summary>The Commands an app offers, each bound to its handler, invoked by name.</summary>
/// <remarks>
/// <para>Key Bindings, menus, the Command Palette, tests and Agents all invoke Commands through this one registry, so a Command reachable from one of them is reachable from all (ADR-0010).</para>
/// <para>Handlers are bound through members the source generator adds to each Command record, so registering and invoking use no reflection and work under NativeAOT.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var registry = new CommandRegistry();
/// registry.Register&lt;SendMessage&gt;(command =&gt; composer.Send(command.Text));
///
/// registry.Invoke("message.send", new(new Dictionary&lt;string, object?&gt; { ["Text"] = "Hello" }));
/// </code>
/// </example>
public sealed class CommandRegistry
{
    /// <summary>The registered Commands, keyed by name.</summary>
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    /// <summary>Gets the registry entries of every registered Command.</summary>
    public IEnumerable<CommandDescriptor> Descriptors => _entries.Values.Select(static entry => entry.Descriptor);

    /// <summary>Binds a handler to a Command and adds the Command's entry to the registry.</summary>
    /// <typeparam name="TCommand">The Command record.</typeparam>
    /// <param name="handler">The handler that runs when the Command is invoked.</param>
    /// <exception cref="ArgumentException">A Command with the same name is already registered.</exception>
    public void Register<TCommand>(Action<TCommand> handler)
        where TCommand : ICommand<TCommand>
    {
        ArgumentNullException.ThrowIfNull(handler);

        var descriptor = TCommand.Descriptor;
        if (!_entries.TryAdd(descriptor.Name, new(descriptor, arguments => handler(TCommand.Create(arguments)))))
            throw new ArgumentException($"A Command named '{descriptor.Name}' is already registered.", nameof(handler));
    }

    /// <summary>Finds the registry entry of a Command.</summary>
    /// <param name="name">The name of the Command.</param>
    /// <param name="descriptor">The entry, or <see langword="null"/> when no Command has that name.</param>
    /// <returns><see langword="true"/> when a Command with that name is registered.</returns>
    public bool TryGetDescriptor(string name, [NotNullWhen(true)] out CommandDescriptor? descriptor)
    {
        ArgumentNullException.ThrowIfNull(name);

        var found = _entries.TryGetValue(name, out var entry);
        descriptor = entry?.Descriptor;

        return found;
    }

    /// <summary>Invokes a Command by name, which builds the Command from its arguments and runs its handler.</summary>
    /// <param name="name">The name of the Command.</param>
    /// <param name="arguments">The arguments, keyed by the Command record's parameter names.</param>
    /// <exception cref="ArgumentException">No Command with that name is registered, a required argument is missing, or an argument has the wrong type.</exception>
    public void Invoke(string name, CommandArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(arguments);

        if (!_entries.TryGetValue(name, out var entry))
            throw new ArgumentException($"No Command named '{name}' is registered.", nameof(name));

        entry.Invoke(arguments);
    }

    /// <summary>A registered Command.</summary>
    /// <param name="Descriptor">The registry entry of the Command.</param>
    /// <param name="Invoke">Builds the Command from its arguments and runs its handler.</param>
    private sealed record Entry(CommandDescriptor Descriptor, Action<CommandArguments> Invoke);
}
