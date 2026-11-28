namespace Gooey.Commands;

/// <summary>The kinds of problem found in a set of Key Bindings.</summary>
public enum KeyBindingProblemKind
{
    /// <summary>The data is not valid JSON, or an entry has no valid chord or Command name.</summary>
    InvalidEntry = 1,

    /// <summary>The binding names a Command that is not registered.</summary>
    UnknownCommand = 2,

    /// <summary>The binding has the same chord as an earlier binding in the same scope, or one of the two chords is the start of the other.</summary>
    Conflict = 3,
}
