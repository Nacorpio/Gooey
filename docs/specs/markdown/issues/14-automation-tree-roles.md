# 14: Automation Tree roles

Status: ready-for-agent
Type: task
Blocked by: 05, and core-framework M7 (automation), not yet ticketed

**What to build:** screen readers and Agents see the structure of rendered Markdown: headings with their levels, lists, tables and links, with their roles (ADR-0008).

- [ ] Headings expose their level, lists and list items their position, tables their rows, columns and headers, and links their target and `link.open` Command.
- [ ] Code blocks expose their language and text.
- [ ] Automation Snapshots of a Markdown View read as compact, structured text.
- [ ] Tests query the Automation Tree of a sample document for each role.
