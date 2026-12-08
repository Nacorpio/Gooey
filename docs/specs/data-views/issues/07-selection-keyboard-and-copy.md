# 07: Selection, keyboard and copy

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 50 and 51 (keyboard and focus)

**What to build:** users select and move through the grid as fast as in a spreadsheet, and copy data into other apps with its columns intact.

- [ ] Selection modes: cell, row and range, with several ranges through Ctrl.
- [ ] Arrows, Home and End, Ctrl+arrow to the edge of the data, Page Up and Page Down, Shift to extend and Ctrl+A to select all.
- [ ] The focused cell is scrolled into view, also across frozen panes.
- [ ] Copy writes TSV and HTML, so Excel keeps the columns, and Markdown as an extra format.
- [ ] Tests drive every key in a headless window and check the clipboard through the public clipboard service.
