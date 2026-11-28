# 05: Invalidation Causes for Signal writes

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** every Signal write is recorded as an Invalidation Cause when it happens (ADR-0011, ADR-0017), so the Inspector can later show which Signal made an Element update. Causes cannot be reconstructed afterwards, so they are recorded from the start.

- [ ] Each write records which Signal changed and why in a preallocated ring buffer.
- [ ] A test or tool can read the recorded causes in order.
- [ ] Recording costs one branch per write when nothing reads the buffer, and allocates 0 bytes either way.
- [ ] Recorded causes never contain the written value, following the privacy rule of ADR-0011.
