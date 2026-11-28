# 01: `text-overflow` and `line-clamp`

Status: ready-for-agent
Type: task
Blocked by: core text layout, not yet ticketed

**What to build:** every Text Element can end with an ellipsis or clamp to a number of lines, as in CSS.

- [ ] `text-overflow: ellipsis` and `line-clamp` are Style properties that follow CSS (ADR-0019).
- [ ] Layout reports whether a Text Element is truncated, as a Signal.
- [ ] The ellipsis is placed at a grapheme cluster boundary and follows the paragraph direction.
- [ ] Layout tests in the headless window cover several widths, emoji sequences, combining marks and right-to-left text.
