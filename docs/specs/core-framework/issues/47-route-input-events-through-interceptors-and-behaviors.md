# 47: Route Input Events through Interceptors and Behaviors

Status: resolved
Type: task
Blocked by: 46

**What to build:** an Input Event travels the fixed route of ADR-0004: Interceptors first, from the root down to the target, then Behaviors on the target and bubbling up. An app can change interaction without subclassing.

- [x] An Interceptor can be attached to an Element for one Input Event kind, and can handle the event (stop it) or let it continue. Interceptors run root to target.
- [x] A Behavior can be attached to an Element, sees the event on the target first and then each ancestor, and can handle it to stop bubbling. An Element can have several Behaviors, run in the order added.
- [x] A Behavior never draws and a Visual never handles input; this is checked by what the public API offers, not by convention.
- [x] The route is built into a reused buffer: dispatching an event allocates nothing and runs no code for Elements that have no Interceptor or Behavior (ADR-0005).
- [x] Interceptors and Behaviors are removed with their Element, and with the Component that added them when it unmounts.
- [x] A headless test shows an Interceptor blocking an event, a Behavior handling it, and bubbling past a Behavior that does not.
- [x] Public API has XML documentation, and `docs/humans/04-input.md` shows the real API in place of the planned one.

## Comments

- **Public API:** `Element`, `Box` and `Text` get `Intercept<TInput>`, `AddBehavior<T>` and `RemoveBehavior`; `Window.Root` is the root Element. In `Gooey.Input`: `Behavior`, `PointerBehavior`, `InputContext` (ref struct), `InputInterceptor<TInput>`, `InputPhase`, `IInputCase<TSelf>` (a case of the Input Event union asks for itself without boxing; the pointer report implements it).
- **Layout of the work:** handlers are stored per Element in copy-on-write arrays, so a handler that adds or removes another does not disturb a dispatch. `Window.Dispatch` builds the route in a reused buffer, and does nothing while `HandlerElementCount` is zero.
- **Target:** the topmost Element under the pointer for press, release and move; the root for leave, cancel and empty area. Hover tracking per Element belongs to ticket 48.
- **Behavior never draws:** `Behavior` and `InputContext` give only `ElementId`s, no Element handle; this is a rule of the API surface, not checked by a test.
- **Not done here:** clipping and scroll offsets in what is hit (49), keyboard (50), route records (53).
- **Allocation:** 1,000 dispatches through an Interceptor and two Behaviors allocate 0 bytes (`InputRoutingTests`).
