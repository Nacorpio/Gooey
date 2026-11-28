# 02: Tool Call Card

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a tool call shows as a card with its name, arguments, state and result, inside the Chat List or on its own.

- [ ] The card shows the tool's name and icon, its arguments as a formatted list, its state, its duration and its result.
- [ ] Collapsed by default; large results are truncated with "show more".
- [ ] It binds to a Span, so state changes redraw only the card.
- [ ] Golden images cover each state, collapsed and expanded.
