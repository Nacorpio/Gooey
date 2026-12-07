# 05: Undo Stack

Status: resolved
Type: task
Blocked by: core-framework 06 (Command registry) and 17 (the Environment)

**What to build:** every editor in a document shares one undo history.

- [x] `UndoStack` is a public type in `Gooey.Components`; an undoable edit is a record with Do and Undo.
- [x] A Transaction groups several edits into one undo step.
- [x] Edits that follow quickly coalesce within a window Token.
- [x] `edit.undo` and `edit.redo` are Commands; a new edit clears the redo history.
- [x] One stack per document, scoped through the Environment, so every view of that document shares it.
- [x] Edits made by an Agent are recorded on the same stack and carry the Agent Badge.

The window is a `CoalesceWindow` property (500 ms by default) and not yet a Token, because Tokens are not in the core yet. The Agent Badge does not exist yet either, so entries carry the Agent name (`UndoEntry.Agent`) that the badge will show. `Gooey.Components` was created for this ticket.
