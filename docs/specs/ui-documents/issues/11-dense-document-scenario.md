# 11: Dense document Scenario and fuzzing

Status: ready-for-agent
Type: task
Blocked by: 03, 05

**What to build:** a Scenario that proves dense generated UI stays within budget, and fuzzing for the parser.

- [ ] A Scenario renders a document of 2,000 Elements with live bindings through the `Gooey.Testing` headless window.
- [ ] Parse-and-render time and allocations get baselines under ADR-0012.
- [ ] Updating bound values allocates 0 bytes per frame.
- [ ] The parser is fuzzed in CI with random and truncated input.
