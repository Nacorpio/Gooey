using Gooey.Commands;

namespace Gooey.Components;

/// <summary>The shared history of a document's undoable edits, which <c>edit.undo</c> and <c>edit.redo</c> walk (ADR-0018).</summary>
/// <remarks>
/// <para>Every editor of a document applies its edits through the same stack, so undo works across views. An app creates one stack per document and provides it through the Environment; every Component under it reads it by type.</para>
/// <para>A <see cref="UndoTransaction"/> groups edits into one step. Outside a transaction, edits with the same <see cref="UndoEdit.CoalesceKey"/> that follow each other within the <see cref="CoalesceWindow"/> join one step. A new edit clears the redo history.</para>
/// <para>Edits made by an Agent are recorded on the same stack, and their entries carry the Agent's name for the Agent Badge. Edits of different Agents, or of an Agent and the user, never join one step.</para>
/// <para>A stack is used from the UI thread only. An edit's actions must not apply edits, undo or redo: the stack refuses that.</para>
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
    private readonly List<UndoEntry> _undoSteps = [];

    /// <summary>The steps that can be redone, with the next one to redo last.</summary>
    private readonly List<UndoEntry> _redoSteps = [];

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
    public bool CanUndo => _undoSteps.Count > 0;

    /// <summary>Gets whether <see cref="Redo"/> has a step to make again.</summary>
    public bool CanRedo => _redoSteps.Count > 0;

    /// <summary>Gets the steps that can be undone, oldest first.</summary>
    public IReadOnlyList<UndoEntry> UndoHistory => _undoSteps;

    /// <summary>Gets the steps that can be redone, with the next one to redo last.</summary>
    public IReadOnlyList<UndoEntry> RedoHistory => _redoSteps;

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
    /// <param name="edit">The edit. Its <see cref="UndoEdit.Do"/> runs now. When it throws, nothing is recorded.</param>
    /// <param name="agent">The name of the Agent making the edit, or <see langword="null"/> when the user makes it. Inside a transaction it must be <see langword="null"/> or the transaction's own.</param>
    /// <exception cref="ArgumentNullException"><paramref name="edit"/> or one of its actions is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="agent"/> differs from the Agent of the open transaction.</exception>
    /// <exception cref="InvalidOperationException">An edit, an undo or a redo is running, and its edits must not make edits of their own.</exception>
    public void Apply(UndoEdit edit, string? agent = null)
    {
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(edit.Do);
        ArgumentNullException.ThrowIfNull(edit.Undo);

        if (_running)
            throw new InvalidOperationException("An edit cannot be applied while an edit, an undo or a redo is running.");

        if (_transaction is not null && agent is not null && !string.Equals(agent, _transaction.Agent, StringComparison.Ordinal))
            throw new ArgumentException("The Agent of an edit must be the Agent of the open transaction.", nameof(agent));

        _running = true;
        try
        {
            edit.Do();
        }
        finally
        {
            _running = false;
        }

        var now = _time.GetTimestamp();
        _redoSteps.Clear();
        if (_transaction is { } transaction)
            transaction.Add(edit);
        else if (_undoSteps.Count > 0 && CanJoin(_undoSteps[^1], edit, agent, now))
        {
            var last = _undoSteps[^1];
            last.Add(edit);
            last.LastEdit = now;
        }
        else
        {
            var entry = new UndoEntry(edit.Label, agent) { IsOpen = edit.CoalesceKey is not null, CoalesceKey = edit.CoalesceKey, LastEdit = now };
            entry.Add(edit);
            _undoSteps.Add(entry);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Starts a group of edits that is undone as one step. Transactions nest, and only the outermost one makes a step, with its label and Agent.</summary>
    /// <param name="label">What the step does, for the undo menu, or <see langword="null"/> to use the label of its first edit.</param>
    /// <param name="agent">The name of the Agent making the edits, or <see langword="null"/> when the user makes them. Inside a transaction it must be <see langword="null"/> or the open transaction's own.</param>
    /// <returns>The transaction. Dispose it to end the group. When an edit throws, the edits before it stay made and are recorded when the transaction ends.</returns>
    /// <exception cref="ArgumentException"><paramref name="agent"/> differs from the Agent of the open transaction.</exception>
    /// <exception cref="InvalidOperationException">An edit, an undo or a redo is running.</exception>
    public UndoTransaction BeginTransaction(string? label = null, string? agent = null)
    {
        if (_running)
            throw new InvalidOperationException("A transaction cannot start while an edit, an undo or a redo is running.");

        if (_transaction is not null && agent is not null && !string.Equals(agent, _transaction.Agent, StringComparison.Ordinal))
            throw new ArgumentException("The Agent of a nested transaction must be the Agent of the open transaction.", nameof(agent));

        _transaction ??= new(label, agent);
        _depth++;

        return new(this, _depth);
    }

    /// <summary>Takes back the newest step. When an edit of the step throws, the exception reaches the caller and the step stays on the stack, with the edits after the failing one already taken back.</summary>
    /// <returns><see langword="true"/> when a step was undone, and <see langword="false"/> when there was none or a transaction is open.</returns>
    /// <exception cref="InvalidOperationException">An edit, an undo or a redo is running.</exception>
    public bool Undo() => Move(_undoSteps, _redoSteps, static entry => entry.Undo());

    /// <summary>Makes the newest undone step again. When an edit of the step throws, the exception reaches the caller and the step stays undone.</summary>
    /// <returns><see langword="true"/> when a step was redone, and <see langword="false"/> when there was none or a transaction is open.</returns>
    /// <exception cref="InvalidOperationException">An edit, an undo or a redo is running.</exception>
    public bool Redo() => Move(_redoSteps, _undoSteps, static entry => entry.Redo());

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

    /// <summary>Ends an open transaction, and records the step when it was the outermost.</summary>
    /// <param name="level">The nesting level the transaction was started at. A transaction that has already ended is ignored.</param>
    internal void EndTransaction(int level)
    {
        if (level != _depth)
            return;

        _depth--;
        if (_depth > 0)
            return;

        var entry = _transaction!;
        _transaction = null;
        if (entry.EditCount == 0)
            return;

        _undoSteps.Add(entry);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Runs the newest step of one list and moves it to the other.</summary>
    /// <param name="from">The list the step is taken from.</param>
    /// <param name="to">The list the step moves to.</param>
    /// <param name="run">Runs the step's edits.</param>
    /// <returns><see langword="true"/> when a step moved.</returns>
    private bool Move(List<UndoEntry> from, List<UndoEntry> to, Action<UndoEntry> run)
    {
        if (_running)
            throw new InvalidOperationException("An undo or a redo cannot run while an edit, an undo or a redo is running.");

        if (from.Count == 0 || _transaction is not null)
            return false;

        var entry = from[^1];
        _running = true;
        try
        {
            run(entry);
        }
        finally
        {
            _running = false;
        }

        from.RemoveAt(from.Count - 1);
        entry.IsOpen = false;
        to.Add(entry);
        Changed?.Invoke(this, EventArgs.Empty);

        return true;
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
