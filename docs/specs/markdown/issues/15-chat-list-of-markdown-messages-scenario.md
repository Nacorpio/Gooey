# 15: Chat List of 100,000 Markdown messages Scenario

Status: ready-for-agent
Type: task
Blocked by: 06

**What to build:** a Chat List of 100,000 Markdown messages scrolls within the same budget as plain-text messages, so choosing Markdown costs a chat app nothing.

- [ ] A Scenario scrolls a virtualized list of 100,000 Markdown messages with mixed content (paragraphs, lists, code blocks, tables).
- [ ] p99 frame time and allocations per frame meet the plain-message Chat List budget, 0 bytes per frame included (ADR-0012).
- [ ] Messages scrolled into view are parsed and laid out once and cached; scrolling back does not re-parse them.
- [ ] Results on the reference machine are recorded in this file.
