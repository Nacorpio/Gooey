# 14: Rich output blocks

Status: ready-for-agent
Type: task
Blocked by: 11, and core-framework M3 (Images), not yet ticketed

**What to build:** a Command writes rich output to the Console through a C# API: styled spans, tables, progress bars, trees and images, all built from the same cell grid.

- [ ] Output can be plain text, styled spans, tables with column sizing, progress bars that update in place, and trees.
- [ ] Image cells show an image across a block of cells through the C# API, with no wire protocol (decision 4 of the spec).
- [ ] Updating a progress bar redraws only its row.
- [ ] Output block types are extensible, so apps can add their own.
- [ ] Golden images cover each block type.
