# 01: Size class and Adaptive

Status: ready-for-agent
Type: task
Blocked by: components Wave 1, and core-framework M3 (layout), not yet ticketed

**What to build:** a Component adapts to the width of its container through a size class, and `Adaptive` shows one Slot per size class.

- [ ] Size classes compact, medium and expanded come from the container's width, with thresholds as Tokens.
- [ ] The current size class is an Environment value; it changes only when a threshold is crossed, so resizing inside a class causes no updates.
- [ ] `Adaptive` takes one Slot per size class; children shared between Slots are not remounted when the size class changes.
- [ ] Tests resize a container in a headless window and assert size class changes, update counts and that shared children keep their state.
