# 02: Read and write a Signal on the UI thread

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app holds a value in a Signal, reads it, writes it, and code that subscribed is notified when the value changes (ADR-0017). This is the base of every later binding between app state and Elements.

- [x] A Signal holds a typed value that can be read and written.
- [x] Subscribers are notified when a write changes the value, and not when a write stores an equal value.
- [x] Unsubscribing stops notifications, and a dropped subscriber does not keep its target alive.
- [x] Steady-state reads and writes allocate 0 bytes, checked by a test.
- [x] Public API has XML documentation in the style of `AGENTS.md`, and tests go through the public API only.

## Comments

- API: `Gooey.Signal<T>` in `src/Gooey/Signal.cs`. `Value` gets and sets; `Subscribe<TTarget>(target, static (target, value) => ...)` returns an `IDisposable` that unsubscribes. There is no strongly held `Subscribe(Action<T>)` on purpose: the Signal holds the target weakly, and a dead target's subscription is dropped at the next changing write.
- Equality is `EqualityComparer<T>.Default`. Notifications run synchronously inside the setter, over the array that existed when the write started (copy-on-write on subscribe and unsubscribe), so a subscriber may unsubscribe during a notification.
- Not done here, left for later tickets: thread checks and queuing writes from other threads to the next frame, Invalidation Causes, Signal Collections. The setter is the single place to add them.
- Allocation tests: measure with `GC.GetAllocatedBytesForCurrentThread()` inside a synchronous `[MethodImpl(NoInlining)]` helper after a warm-up loop, never across an `await` (see `SignalTests.Steady_state_reads_and_writes_allocate_nothing`).
- TUnit's `IsEquivalentTo` on collections is marked `RequiresUnreferencedCode` and breaks the build (IL2026 as error). Compare `string.Join(",", list)` with `IsEqualTo` instead.
