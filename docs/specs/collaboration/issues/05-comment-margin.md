# 05: Comment Margin

Status: ready-for-agent
Type: task
Blocked by: 03, 04

**What to build:** threads beside the content, aligned to their anchors, that never overlap.

- [ ] Each thread sits at its anchor's y position; overlapping threads stack, and the active thread keeps its position while neighbors move away.
- [ ] Moves animate on the Animation Clock and snap under Reduced Motion.
- [ ] In narrow windows, the margin collapses into markers that open a thread in a Popover or the Details Pane.
- [ ] Only visible threads are laid out.
- [ ] Tests step the Animation Clock by hand and resize the window across the collapse width.
