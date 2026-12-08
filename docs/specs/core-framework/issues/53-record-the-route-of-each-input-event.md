# 53: Record the route of each Input Event

Status: resolved
Type: task
Blocked by: 47

**What to build:** a developer can see why an event did what it did: which Interceptors and Behaviors saw it and which one handled it (ADR-0011).

- [x] Each dispatched Input Event leaves a record of its kind, its target and every Interceptor and Behavior it reached, with the one that handled it. Records are kept in a preallocated ring buffer.
- [x] Recording is off unless a diagnostics consumer asks for it, and costs nothing per event while off.
- [x] Records name Interceptors and Behaviors with a stable label an app can set, else the type name, without reflection (NativeAOT).
- [x] The Frame Timeline can tell which frame an Input Event led to.
- [x] A test checks the route of a handled, a blocked and an unhandled event.
- [x] `docs/humans/10-developer-tools.md` shows how to read the records.

## Comments

- **Public API:** `Window.InputRoute` (`InputRouteLog`: `Start`, `Stop`, `IsRecording`, `Capacity`, `EventsRecorded`, `CopyRecent`, `CopySteps`), `InputRouteRecord` (kind, pointer kind, target, handled, timestamp, `FramesPresentedBefore`, `FrameNumber`) and `InputRouteStep` (Element, phase, handled, `Label`). Labels: `Behavior.Label`, and an optional `label` argument of `Intercept<TInput>` on `Element`, `Box` and `Text`; the default is the type name (`Interceptor<PointerInput>` for an Interceptor).
- **Cost while off:** `Window.Dispatch` reads one volatile field and calls the log only when it is set. A test checks 1,000 dispatches allocate 0 bytes while off and while recording.
- **Frames:** a record has no mutable frame field. `FrameNumber` is `FramesPresentedBefore + 1`, the number of the first frame presented after the dispatch. The Frame Timeline and the Flight Recorder file are unchanged.
- **Limits:** 256 events with 32 steps each, set by constants; steps beyond 32 are counted in `StepsDropped`. A handler that throws leaves no record. Recording takes a lock per step, which is only paid while on.
- **Not built:** showing the log in the Inspector.
