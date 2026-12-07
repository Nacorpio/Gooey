namespace Gooey.Components;

/// <summary>An open group of edits that the <see cref="UndoStack"/> undoes as one step; disposing it ends the group.</summary>
public readonly struct UndoTransaction : IDisposable
{
    /// <summary>The stack the transaction belongs to, or <see langword="null"/> for a default value.</summary>
    private readonly UndoStack? _stack;

    /// <summary>Creates a handle on the stack's open transaction.</summary>
    /// <param name="stack">The stack.</param>
    internal UndoTransaction(UndoStack stack) => _stack = stack;

    /// <summary>Ends the group. The step is recorded when the outermost transaction ends, and not at all when it holds no edits.</summary>
    public void Dispose() => _stack?.EndTransaction();
}
