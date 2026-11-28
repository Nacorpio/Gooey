---
status: accepted
---

# Customization never runs per frame, and frames allocate nothing

Customization is resolved when an Element is created or when its interaction state changes, never during a frame. Style builders run once and produce flat Style tables; a state change swaps a table index. Custom drawing is cached in a layer and runs again only when invalidated. Behaviors and Interceptors run only when an Input Event arrives. Steady-state frames (for example scrolling a long Chat List) must allocate zero bytes, and a CI test enforces this with `GC.GetAllocatedBytesForCurrentThread`. Without this rule, deep customization and high performance contradict each other, and allocations return one feature at a time.
