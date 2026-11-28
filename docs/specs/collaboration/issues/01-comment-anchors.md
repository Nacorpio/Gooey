# 01: Comment Anchors

Status: ready-for-agent
Type: task
Blocked by: rich-text-editing 01, code-and-text-views 01

**What to build:** a comment stays attached to what it discusses while the content changes.

- [ ] Text Range, Element Anchor, Canvas Point and Image Region anchor kinds in `Gooey.Collaboration`; apps can register their own.
- [ ] Text Ranges map through rich text Steps and Text Buffer edits.
- [ ] An anchor whose target is deleted becomes detached and keeps the text or place it was attached to.
- [ ] Property tests map Text Ranges through random Step sequences and Text Buffer edits; a test deletes the target and checks the detached state.
