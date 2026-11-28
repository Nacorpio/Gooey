# 02: Truncation Strategy

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** apps choose where text is cut, and paths keep their file name.

- [ ] `ITruncationStrategy` is a public Strategy that runs in the layout pass with the assigned width and allocates nothing per frame.
- [ ] Built-in End, Start, Middle and Path modes; Path keeps the file name and drops whole folders first.
- [ ] Every mode cuts at grapheme cluster boundaries and places the ellipsis by paragraph direction.
- [ ] Layout tests cover each mode at several widths, with Latin, emoji and right-to-left text.
