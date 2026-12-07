using Gooey.Commands;

namespace Gooey.Components;

/// <summary>Takes back the newest step of the document's undo history, when there is one.</summary>
[Command("edit.undo", Risk = CommandRisk.Reversible)]
public sealed partial record UndoLast;

/// <summary>Makes the newest undone step of the document's undo history again, when there is one.</summary>
[Command("edit.redo", Risk = CommandRisk.Reversible)]
public sealed partial record RedoLast;
