# 03: Tracer Rich Text Box

Status: ready-for-agent
Type: task
Blocked by: 02, markdown 05 (block renderers)

**What to build:** a Rich Text Box that shows and edits a formatted document, drawn by the Markdown View's renderers.

- [ ] The Rich Text Box draws its blocks with the Markdown View's block renderers and adds a caret and selection layer.
- [ ] Typing, Backspace, Delete and Enter edit the document through Steps; Enter splits blocks, and Enter in an empty list item leaves the list.
- [ ] Clipboard copy, cut and plain paste come from the core Text editing milestone.
- [ ] Code blocks highlight through `ISyntaxHighlighter`.
- [ ] A golden image matches the Markdown View drawing the same document.
