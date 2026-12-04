namespace Gooey.Commands;

/// <summary>A Command record, implemented by the source generator for each record marked with <see cref="CommandAttribute"/>.</summary>
/// <typeparam name="TSelf">The Command record itself.</typeparam>
public interface ICommand<TSelf>
    where TSelf : ICommand<TSelf>
{
    /// <summary>Gets the Command registry entry of the Command.</summary>
    public static abstract CommandDescriptor Descriptor { get; }

    /// <summary>Creates the Command from its arguments.</summary>
    /// <param name="arguments">The arguments, keyed by parameter name.</param>
    /// <returns>The Command.</returns>
    /// <exception cref="ArgumentException">A required argument is missing, or an argument has the wrong type.</exception>
    public static abstract TSelf Create(CommandArguments arguments);
}
