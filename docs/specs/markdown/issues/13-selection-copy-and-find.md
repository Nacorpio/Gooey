# 13: Selection, copy across blocks, and find in page

Status: ready-for-agent
Type: task
Blocked by: 05, core-framework 55 (drag gestures) and 50 (keyboard events), and the core text editing milestone (selection model, clipboard), not yet ticketed

**What to build:** a user selects text across paragraphs, lists and code blocks, copies it as plain text or Markdown, and finds text in a long answer.

- [ ] Selection spans blocks by drag and by keyboard, with word and paragraph selection.
- [ ] Copy places plain text and the Markdown source on the clipboard.
- [ ] Find highlights matches across the Markdown View and moves between them, through the shared Find and Replace Bar (`docs/specs/code-and-text-views/spec.md`).
- [ ] Selection, copy and find are Commands.
- [ ] Tests cover selection across block kinds, both copy formats and find.
