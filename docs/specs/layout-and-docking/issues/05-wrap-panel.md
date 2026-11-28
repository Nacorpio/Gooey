# 05: Wrap Panel

Status: ready-for-agent
Type: task
Blocked by: core-framework M3 (layout and virtualization), not yet ticketed

**What to build:** a virtualized layout that wraps thousands of items onto new lines.

- [ ] Items flow onto new lines in the reading direction, and right-to-left mirrors them.
- [ ] Items have one uniform size, or are measured one by one with estimated sizes for items not yet seen.
- [ ] Only visible items are realized; keyboard focus moves by row and column.
- [ ] Scrolling 10,000 items allocates nothing per frame after warm-up.
