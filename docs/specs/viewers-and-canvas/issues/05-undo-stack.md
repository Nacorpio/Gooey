# 05: Undo Stack

Status: ready-for-agent
Type: task
Blocked by: core-framework 06 (Command registry) and 17 (the Environment)

**What to build:** every editor in a document shares one undo history.

- [ ] `UndoStack` is a public type in `Gooey.Components`; an undoable edit is a record with Do and Undo.
- [ ] A Transaction groups several edits into one undo step.
- [ ] Edits that follow quickly coalesce within a window Token.
- [ ] `edit.undo` and `edit.redo` are Commands; a new edit clears the redo history.
- [ ] One stack per document, scoped through the Environment, so every view of that document shares it.
- [ ] Edits made by an Agent are recorded on the same stack and carry the Agent Badge.
