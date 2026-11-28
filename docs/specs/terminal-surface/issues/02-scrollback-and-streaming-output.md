# 02: Scrollback and streaming output

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** output streams into the Terminal Surface faster than a person can read, older lines move into scrollback, and the user can scroll back through a long session without memory growing without bound.

- [ ] Scrollback is a ring buffer with a configurable line limit, and never allocates per line.
- [ ] The surface scrolls programmatically to any line, and follows new output unless the user has scrolled away.
- [ ] A Scenario streams output into the surface and scrolls a 100,000-line scrollback, at 0 bytes allocated per frame (ADR-0012).
- [ ] Memory per scrollback line is measured and recorded in this file.
