# 01: Schema, document tree and Steps

Status: ready-for-agent
Type: task
Blocked by: viewers-and-canvas 05 (Undo Stack)

**What to build:** a rich text document that can only be valid and changes only through invertible Steps.

- [ ] `Gooey.RichText` holds the Schema, the immutable block tree and integer positions.
- [ ] The default Schema has paragraph, heading, list, list item, quote and code block nodes, and bold, italic, underline, strikethrough, code and link Marks; apps can extend or replace it.
- [ ] Steps replace a range, add or remove a Mark, and change node attributes; each has an inverse and a position map.
- [ ] Steps are grouped into Undo Stack Transactions; a Step that would break the Schema fails.
- [ ] Property tests apply random Step sequences, invert them and check the original document; position maps are checked across sequences.
