# 14: Cold-start budget in CI

Status: ready-for-agent
Type: task
Blocked by: 13

**What to build:** the NativeAOT smoke app opens a window showing the rectangle and the line of text, and CI measures its time from process start to the first presented frame against the 150 ms budget of ADR-0012. This closes M1.

- [ ] The smoke app shows the rounded rectangle and the line of text.
- [ ] CI measures cold start to first presented frame on every change.
- [ ] Timing is judged against a baseline from the same runner type with a tolerance, as the spec states; the first calibrated number on the reference machine is recorded with that machine's specifications.
- [ ] The idle-window budget from ticket 11 also passes for the smoke app.
- [ ] `docs/humans/` guides that describe rendering and the frame loop are checked against what M1 built, and updated where they differ.
