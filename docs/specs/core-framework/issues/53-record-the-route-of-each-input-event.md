# 53: Record the route of each Input Event

Status: ready-for-agent
Type: task
Blocked by: 47

**What to build:** a developer can see why an event did what it did: which Interceptors and Behaviors saw it and which one handled it (ADR-0011).

- [ ] Each dispatched Input Event leaves a record of its kind, its target and every Interceptor and Behavior it reached, with the one that handled it. Records are kept in a preallocated ring buffer.
- [ ] Recording is off unless a diagnostics consumer asks for it, and costs nothing per event while off.
- [ ] Records name Interceptors and Behaviors with a stable label an app can set, else the type name, without reflection (NativeAOT).
- [ ] The Frame Timeline can tell which frame an Input Event led to.
- [ ] A test checks the route of a handled, a blocked and an unhandled event.
- [ ] `docs/humans/10-developer-tools.md` shows how to read the records.
