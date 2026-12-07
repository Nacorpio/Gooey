namespace Gooey.Components;

/// <summary>One undoable change to a document: what makes it, and what takes it back.</summary>
/// <remarks>
/// <para><see cref="Do"/> and <see cref="Undo"/> must be inverses, and both must be safe to run any number of times in turn. The <see cref="UndoStack"/> runs <see cref="Do"/> once when the edit is applied, and again on every redo.</para>
/// <para>Edits with the same <see cref="CoalesceKey"/> that follow each other within the <see cref="UndoStack.CoalesceWindow"/> are undone as one step, which suits typing and nudging.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var edit = new UndoEdit(
///     Do: () =&gt; title.Value = "Groceries",
///     Undo: () =&gt; title.Value = previous,
///     Label: "Rename list");
/// </code>
/// </example>
/// <param name="Do">Makes the change.</param>
/// <param name="Undo">Takes the change back.</param>
/// <param name="Label">What the edit did, for the undo menu, or <see langword="null"/> for none.</param>
/// <param name="CoalesceKey">Edits that follow each other with an equal key join one undo step, or <see langword="null"/> to never join.</param>
public sealed record UndoEdit(Action Do, Action Undo, string? Label = null, object? CoalesceKey = null);
