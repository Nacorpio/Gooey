# 02: Comment store and thread data

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** threads load, save and update live, and a comment is never lost.

- [ ] `ICommentStore` is a public Strategy that loads, saves and retries threads; threads arrive as Signals.
- [ ] Posting is optimistic: a comment is "sending" until confirmed; a failure keeps its text with retry and delete.
- [ ] Unread state is tracked per user through the store.
- [ ] Tests use fake stores that are slow, failing and offline.
