# 06: Resize with reflow

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** when the Terminal Surface is resized, wrapped lines reflow to the new width, including those in scrollback, so text is never cut off or left broken.

- [ ] Lines wrapped by width are marked as soft wraps and rejoin or rewrap when the width changes.
- [ ] The cursor and the scroll position stay on the same content after a resize.
- [ ] Reflow of a 100,000-line scrollback finishes within a stated time, measured and recorded in this file.
- [ ] Tests resize a filled surface and check the resulting lines.
