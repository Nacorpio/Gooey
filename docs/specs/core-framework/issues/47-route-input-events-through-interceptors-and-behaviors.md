# 47: Route Input Events through Interceptors and Behaviors

Status: ready-for-agent
Type: task
Blocked by: 46

**What to build:** an Input Event travels the fixed route of ADR-0004: Interceptors first, from the root down to the target, then Behaviors on the target and bubbling up. An app can change interaction without subclassing.

- [ ] An Interceptor can be attached to an Element for one Input Event kind, and can handle the event (stop it) or let it continue. Interceptors run root to target.
- [ ] A Behavior can be attached to an Element, sees the event on the target first and then each ancestor, and can handle it to stop bubbling. An Element can have several Behaviors, run in the order added.
- [ ] A Behavior never draws and a Visual never handles input; this is checked by what the public API offers, not by convention.
- [ ] The route is built into a reused buffer: dispatching an event allocates nothing and runs no code for Elements that have no Interceptor or Behavior (ADR-0005).
- [ ] Interceptors and Behaviors are removed with their Element, and with the Component that added them when it unmounts.
- [ ] A headless test shows an Interceptor blocking an event, a Behavior handling it, and bubbling past a Behavior that does not.
- [ ] Public API has XML documentation, and `docs/humans/04-input.md` shows the real API in place of the planned one.
