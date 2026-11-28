# 09: Chat List GIF scenario budget in CI

Status: ready-for-agent
Type: task
Blocked by: 06, 07

**What to build:** the performance scenario from the spec runs in CI (ADR-0012), so a change that makes dense GIF screens slower or heavier fails the build.

- [ ] A scenario scrolls a Chat List of 100,000 messages in which every tenth message contains a GIF, with 30 GIFs visible and playing.
- [ ] CI fails if p99 frame time exceeds the Chat List budget.
- [ ] CI fails if any bytes are allocated per frame.
- [ ] CI fails if decoded-frame memory exceeds the window's budget.
- [ ] Results are recorded so they can be compared with the competitors named in ADR-0012.
