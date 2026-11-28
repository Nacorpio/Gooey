# 07: Automation, golden images and the Scenario

Status: ready-for-agent
Type: task
Blocked by: 03, 04, 05, 06

**What to build:** comments are usable by Agents and screen readers, verified visually, and cheap in dense documents.

- [ ] `comment.add`, `comment.reply`, `comment.edit` and `comment.resolve` are Commands with generated schemas; Agent comments are labeled.
- [ ] Automation exposes threads as a list with author, time, resolved state and anchored text.
- [ ] Golden images (WARP) of sending, failed, resolved and detached threads, margin stacking, collapsed markers and decorations, at each Density, light, dark, high contrast and right-to-left.
- [ ] Scenario: scrolling a document with 1,000 Comment Threads in the Comment Margin, at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
