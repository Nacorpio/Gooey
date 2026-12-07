namespace Gooey.Components;

/// <summary>One step of the undo history: the edits that a single undo or redo runs together.</summary>
public sealed class UndoEntry
{
    /// <summary>The edits of the step, in the order they were made.</summary>
    private readonly List<UndoEdit> _edits = [];

    /// <summary>Creates an entry that holds no edits yet.</summary>
    /// <param name="label">What the step did, or <see langword="null"/> for none.</param>
    /// <param name="agent">The name of the Agent that made the step, or <see langword="null"/> for the user.</param>
    internal UndoEntry(string? label, string? agent)
    {
        Label = label;
        Agent = agent;
    }

    /// <summary>Gets what the step did, for the undo menu. The default is <see langword="null"/>.</summary>
    public string? Label { get; private set; }

    /// <summary>Gets the name of the Agent that made the step, which the Agent Badge shows, or <see langword="null"/> when the user made it.</summary>
    public string? Agent { get; }

    /// <summary>Gets the number of edits the step runs.</summary>
    public int EditCount => _edits.Count;

    /// <summary>Gets whether a later edit may still join this step.</summary>
    internal bool IsOpen { get; set; }

    /// <summary>Gets or sets the key that a later edit must equal to join this step.</summary>
    internal object? CoalesceKey { get; set; }

    /// <summary>Gets or sets when the step last received an edit, on the stack's time source.</summary>
    internal long LastEdit { get; set; }

    /// <summary>Adds an edit to the step.</summary>
    /// <param name="edit">The edit, which has already been made.</param>
    internal void Add(UndoEdit edit)
    {
        _edits.Add(edit);
        Label ??= edit.Label;
    }

    /// <summary>Takes every edit back, last first.</summary>
    internal void Undo()
    {
        for (var i = _edits.Count - 1; i >= 0; i--)
            _edits[i].Undo();
    }

    /// <summary>Makes every edit again, first first.</summary>
    internal void Redo()
    {
        foreach (var edit in _edits)
            edit.Do();
    }
}
