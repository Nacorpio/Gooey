# 02: Inline parser

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** the parser handles everything inside blocks, so the full CommonMark spec suite passes.

- [ ] Emphasis and strong emphasis, code spans, links and images (inline and reference), autolinks, backslash escapes, entity references, hard and soft line breaks, and raw inline HTML (kept as text).
- [ ] Inline content of the open block is re-parsed on append; inline content of closed blocks is never re-parsed.
- [ ] The full CommonMark spec suite passes.
- [ ] Inline parsing allocates 0 bytes in steady state.
