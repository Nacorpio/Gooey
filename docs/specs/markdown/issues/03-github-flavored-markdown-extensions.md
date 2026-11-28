# 03: GitHub Flavored Markdown extensions

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** the parser handles the GitHub Flavored Markdown extensions that LLMs actually produce.

- [ ] Tables with alignment, task list items, strikethrough, extended autolinks, and footnotes.
- [ ] A table that is still streaming in parses its rows as they arrive, without re-parsing earlier rows.
- [ ] The GFM spec tests for these extensions pass.
- [ ] Each extension is an extension syntax registered with the parser, the same way an app adds its own (ticket 10).
