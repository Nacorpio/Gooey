using Gooey.Commands;

namespace Gooey.Components;

/// <summary>The shared history of a document's undoable edits, which <c>edit.undo</c> and <c>edit.redo</c> walk (ADR-0018).</summary>
/// <remarks>
/// <para>Every editor of a document applies its edits through the same stack, so undo works across views. An app creates one stack per document and provides it through the Environment; every Component under it reads it by type.</para>
/// <para>A <see cref="UndoTransaction"/> groups edits into one step. Outside a transaction, edits with the same <see cref="UndoEdit.CoalesceKey"/> that follow each other within the <see cref="CoalesceWindow"/> join one step. A new edit clears the redo history.</para>
/// <para>Edits made by an Agent are recorded on the same stack, and their entries carry the Agent's name for the Agent Badge. Edits of different Agents, or of an Agent and the user, never join one step.</para>
/// <para>A stack is used from the UI thread only.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var undo = new UndoStack();
/// var environment = EnvironmentValues.Empty.With(undo);
///
/// undo.Apply(new(() =&gt; count++, () =&gt; count--, "Increment"));
///
/// using (undo.BeginTransaction("Add three"))
/// {
///     for (var i = 0; i &lt; 3; i++)
///         undo.Apply(new(() =&gt; count++, () =&gt; count--));
/// }
///
/// undo.Undo();   // takes back all three
/// </code>
/// </example>
public sealed class UndoStack
{
    /// <summary>The steps that can be undone, oldest first.</summary>
    private readonly List<UndoEntry> _undo = [];

    /// <summary>The steps that can be redone, with the next one to redo last.</summary>
    private readonly List<UndoEntry> _redo = [];

    /// <summary>The time source that edits are timed on.</summary>
    private readonly TimeProvider _time;

    /// <summary>The step that the open transaction collects edits into, or <see langword="null"/> when none is open.</summary>
    private UndoEntry? _transaction;

    /// <summary>The number of open transactions, which nest.</summary>
    private int _depth;

    /// <summary>Whether an undo or a redo is running its edits.</summary>
    private bool _running;

    /// <summary>The longest gap between two edits with the same key that still joins them.</summary>
    private TimeSpan _coalesceWindow = TimeSpan.FromMilliseconds(500);

    /// <summary>Creates a stack with no history.</summary>
    /// <param name="time">The time source that edits are timed on, or <see langword="null"/> for <see cref="TimeProvider.System"/>.</param>
    public UndoStack(TimeProvider? time = null) => _time = time ?? TimeProvider.System;

    /// <summary>Occurs when an edit is applied, a step is undone or redone, or the history is cleared.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets whether <see cref="Undo"/> has a step to take back.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Gets whether <see cref="Redo"/> has a step to make again.</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Gets the steps that can be undone, oldest first.</summary>
    public IReadOnlyList<UndoEntry> UndoHistory => _undo;

    /// <summary>Gets the steps that can be redone, with the next one to redo last.</summary>
    public IReadOnlyList<UndoEntry> RedoHistory => _redo;

    /// <summary>Gets or sets the longest gap between two edits with the same key that still joins them into one step. The default is 500 milliseconds.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public TimeSpan CoalesceWindow
    {
        get => _coalesceWindow;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, TimeSpan.Zero);

            _coalesceWindow = value;
        }
    }

    /// <summary>Makes an edit and records it, which clears the redo history.</summary>
    /// <param name="edit">The edit. Its <see cref="UndoEdit.Do"/> runs now.</param>
    /// <param name="agent">The name of the Agent making the edit, or <see langword="null"/> when the user makes it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="edit"/> or one of its actions is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">An undo or a redo is running, whose edits must not make edits of their own.</exception>
    public void Apply(UndoEdit edit, string? agent = null)
    {
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(edit.Do);
        ArgumentNullException.ThrowIfNull(edit.Undo);

        if (_running)
            throw new InvalidOperationException("An edit cannot be applied while an undo or a redo is running.");

        edit.Do();

        var now = _time.GetTimestamp();
        if (_transaction is { } transaction)
        {
            transaction.Add(edit);
            _redo.Clear();
            Changed?.Invoke(this, EventArgs.Empty);

            return;
        }

        _redo.Clear();
        if (_undo.Count > 0 && CanJoin(_undo[^1], edit, agent, now))
        {
            var last = _undo[^1];
            last.Add(edit);
            last.LastEdit = now;
        }
        else
        {
            var entry = new UndoEntry(edit.Label, agent) { IsOpen = edit.CoalesceKey is not null, CoalesceKey = edit.CoalesceKey, LastEdit = now };
            entry.Add(edit);
            _undo.Add(entry);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Starts a group of edits that is undone as one step. Transactions nest, and only the outermost one makes a step.</summary>
    /// <param name="label">What the step does, for the undo menu, or <see langword="null"/> to use the label of its first edit.</param>
    /// <param name="agent">The name of the Agent making the edits, or <see langword="null"/> when the user makes them.</param>
    /// <returns>The transaction. Dispose it to end the group.</returns>
    /// <exception cref="InvalidOperationException">An undo or a redo is running.</exception>
    public UndoTransaction BeginTransaction(string? label = null, string? agent = null)
    {
        if (_running)
            throw new InvalidOperationException("A transaction cannot start while an undo or a redo is running.");

        _transaction ??= new(label, agent);
        _depth++;

        return new(this);
    }

    /// <summary>Takes back the newest step.</summary>
    /// <returns><see langword="true"/> when a step was undone, and <see langword="false"/> when there was none.</returns>
    /// <exception cref="InvalidOperationException">A transaction is open, or an undo or a redo is already running.</exception>
    public bool Undo()
    {
        ThrowIfBusy();
        if (_undo.Count == 0)
            return false;

        _running = true;
        try
        {
            var entry = _undo[^1];
            entry.Undo();
            _undo.RemoveAt(_undo.Count - 1);
            entry.IsOpen = false;
            _redo.Add(entry);
        }
        finally
        {
            _running = false;
        }

        Changed?.Invoke(this, EventArgs.Empty);

        return true;
    }

    /// <summary>Makes the newest undone step again.</summary>
    /// <returns><see langword="true"/> when a step was redone, and <see langword="false"/> when there was none.</returns>
    /// <exception cref="InvalidOperationException">A transaction is open, or an undo or a redo is already running.</exception>
    public bool Redo()
    {
        ThrowIfBusy();
        if (_redo.Count == 0)
            return false;

        _running = true;
        try
        {
            var entry = _redo[^1];
            entry.Redo();
            _redo.RemoveAt(_redo.Count - 1);
            entry.IsOpen = false;
            _undo.Add(entry);
        }
        finally
        {
            _running = false;
        }

        Changed?.Invoke(this, EventArgs.Empty);

        return true;
    }

    /// <summary>Forgets the whole history, for example when the document is reloaded.</summary>
    /// <exception cref="InvalidOperationException">A transaction is open, or an undo or a redo is running.</exception>
    public void Clear()
    {
        if (_running || _transaction is not null)
            throw new InvalidOperationException("The history cannot be cleared while a transaction is open or an undo or a redo is running.");

        if (_undo.Count == 0 && _redo.Count == 0)
            return;

        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Binds the <c>edit.undo</c> and <c>edit.redo</c> Commands to this stack.</summary>
    /// <param name="registry">The registry to add them to.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The registry already has one of the Commands.</exception>
    public void RegisterCommands(CommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        registry.Register<UndoLast>(_ => Undo());
        registry.Register<RedoLast>(_ => Redo());
    }

    /// <summary>Ends one open transaction, and records the step when it was the outermost.</summary>
    internal void EndTransaction()
    {
        if (_depth == 0)
            return;

        _depth--;
        if (_depth > 0)
            return;

        var entry = _transaction!;
        _transaction = null;
        if (entry.EditCount == 0)
            return;

        _undo.Add(entry);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Checks that an undo or a redo may start.</summary>
    /// <exception cref="InvalidOperationException">A transaction is open, or an undo or a redo is running.</exception>
    private void ThrowIfBusy()
    {
        if (_running || _transaction is not null)
            throw new InvalidOperationException("An undo or a redo cannot run while a transaction is open or another undo or redo is running.");
    }

    /// <summary>Checks whether an edit joins the newest step.</summary>
    /// <param name="last">The newest step.</param>
    /// <param name="edit">The new edit.</param>
    /// <param name="agent">The Agent making the new edit, or <see langword="null"/> for the user.</param>
    /// <param name="now">The time of the new edit.</param>
    /// <returns><see langword="true"/> when the step is open, the keys are equal, the same maker made both, and the gap is within the window.</returns>
    private bool CanJoin(UndoEntry last, UndoEdit edit, string? agent, long now) =>
        last.IsOpen
        && edit.CoalesceKey is not null
        && Equals(last.CoalesceKey, edit.CoalesceKey)
        && string.Equals(last.Agent, agent, StringComparison.Ordinal)
        && _time.GetElapsedTime(last.LastEdit, now) <= _coalesceWindow;
}
