namespace Gooey.Commands;

/// <summary>Why a Command that a Key Binding invoked did not run to the end.</summary>
public enum CommandFailureKind : byte
{
    /// <summary>No Command with the name of the binding is registered.</summary>
    UnknownCommand,

    /// <summary>The arguments of the binding do not fit the Command, or its handler threw.</summary>
    Failed,
}
