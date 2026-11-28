# 15: Comparison with Windows Terminal, Alacritty and WezTerm

Status: ready-for-agent
Type: task
Blocked by: 02, 05

**What to build:** measured evidence that the Terminal Surface meets the spec's performance targets against the best terminals on the same machine (ADR-0012).

- [ ] Throughput: printing a large text file, timed in the Terminal Surface and in Windows Terminal, Alacritty and WezTerm.
- [ ] Key press to presented frame latency, measured the same way for each.
- [ ] Memory per scrollback line for each.
- [ ] The method and results on the reference machine are recorded in this file, with any target that is missed and why.
- [ ] Gooey's own numbers run as Scenarios in CI against their baseline, so they cannot regress unnoticed.
