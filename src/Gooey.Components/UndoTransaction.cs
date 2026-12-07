namespace Gooey.Components;

/// <summary>An open group of edits that the <see cref="UndoStack"/> undoes as one step; disposing it ends the group.</summary>
public readonly struct UndoTransaction : IDisposable
{
    /// <summary>The stack the transaction belongs to, or <see langword="null"/> for a default value.</summary>
    private readonly UndoStack? _stack;

    /// <summary>The nesting level the transaction was started at.</summary>
    private readonly int _level;

    /// <summary>Creates a handle on the stack's open transaction.</summary>
    /// <param name="stack">The stack.</param>
    /// <param name="level">The nesting level the transaction was started at.</param>
    internal UndoTransaction(UndoStack stack, int level)
    {
        _stack = stack;
        _level = level;
    }

    /// <summary>Ends the group. The step is recorded when the outermost transaction ends, and not at all when it holds no edits. Disposing a transaction again does nothing.</summary>
    public void Dispose() => _stack?.EndTransaction(_level);
}
