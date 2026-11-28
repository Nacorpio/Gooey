# 06: `ISyntaxHighlighter` and the plain highlighter

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** code shows syntax colors from the Theme, highlighted without blocking typing.

- [ ] `ISyntaxHighlighter` is a public Strategy in `Gooey.Components`: incremental, on worker threads, against Snapshots.
- [ ] It returns token spans that map to syntax color Tokens in the Theme.
- [ ] A plain highlighter colors keywords, strings, comments and numbers for a configurable keyword list.
- [ ] Edits re-highlight only the changed region; stale results for an older Snapshot are dropped.
