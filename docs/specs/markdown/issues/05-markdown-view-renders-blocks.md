# 05: Markdown View renders blocks

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 26 (flexbox) and 27 (wrapped Text)

**What to build:** an app shows a Markdown string in a Markdown View and sees it rendered as native Gooey Elements, not HTML or a web view.

- [ ] Headings 1 to 6, paragraphs with inline styles, lists, block quotes, thematic breaks, inline code and plain code blocks render with default styles.
- [ ] Each block is an Element in the Element store (ADR-0003), so Markdown messages virtualize like plain text.
- [ ] Each block kind has a replaceable renderer, using the Strategy seam that ticket 10 opens to apps.
- [ ] Golden images cover every block kind.
- [ ] Frames allocate 0 bytes once the Markdown is rendered.
