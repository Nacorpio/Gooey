# 02: Column virtualization and frozen panes

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a grid with two hundred columns scrolls sideways as smoothly as it scrolls down, with columns frozen at either side and the headers frozen at the top.

- [ ] Columns are virtualized; a frame costs only the visible cells.
- [ ] Columns can be frozen at the start and the end, and header rows at the top, each in a pane that scrolls along one axis only, with a divider drawn by the Theme.
- [ ] Frozen panes mirror in right-to-left layouts.
- [ ] Scrolling 1,000,000 rows by 200 columns horizontally and vertically allocates 0 bytes per frame.
- [ ] Golden images cover frozen dividers on both sides, in left-to-right and right-to-left layouts.
