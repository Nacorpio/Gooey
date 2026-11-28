# 03: Limits on depth, Elements and text

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a runaway model cannot freeze the app with a huge document.

- [ ] Default limits: depth 32, 2,000 Elements and 100 KB of text. The limit of 64 patches per frame is declared here and enforced in Stage 2.
- [ ] Each host can change the limits.
- [ ] Going over a limit stops rendering at that node, shows an error placeholder, and adds an error naming the limit to the error list.
- [ ] Checking limits allocates nothing beyond the parse itself.
- [ ] Tests cover each limit below, at and above its value, and a host override.
