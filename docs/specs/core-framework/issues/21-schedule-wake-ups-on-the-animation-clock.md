# 21: Schedule wake-ups on the Animation Clock

Status: resolved
Type: task
Blocked by: 16

**What to build:** a Component asks its window's Animation Clock to wake it at a given time, for timed work such as GIF frames, caret blinking and relative timestamps. The window stays in the On Demand Render Mode and sleeps until the earliest scheduled time (ADR-0007, ADR-0009). Transitions, Springs and Continuous mode arrive in M6 on the same clock.

- [x] Each window has an Animation Clock, read from the Environment where a Component needs it.
- [x] A scheduled wake-up runs on the UI thread at the start of a frame, never before its time; the window waits for the earliest one without polling.
- [x] A wake-up that changes nothing presents no frame.
- [x] A wake-up can be cancelled, and unmounting a Component cancels the wake-ups it scheduled.
- [x] A test can pause, slow down and step the clock by hand, and the results are deterministic without real waiting.
- [x] A window with no pending wake-up and no change presents 0 frames.
- [x] Rescheduling a repeating wake-up allocates 0 bytes.
- [x] The Windows platform and the headless platform both implement the wait behind the platform interface (ADR-0016).
- [x] The guide on the frame loop in `docs/humans/` describes wake-ups.

## Comments

- Public API in `Gooey`: `AnimationClock` (`Now`, `IsPaused`, `Rate`, `Pause`, `Resume`, `Step`, `CreateWakeUp<TState>`, `Schedule<TState>`), `WakeUp` (`IsScheduled`, `Due`, `Schedule`, `ScheduleAt`, `Cancel`, `Dispose`), `Window.AnimationClock`, which the window also provides in its Environment, `IPlatform.Time` (a `TimeProvider`, with a default of `TimeProvider.System`) and `IPlatformWindow.RequestFrameAfter`, which every platform window must implement. In `Gooey.Testing`: `ManualTimeProvider`, `HeadlessPlatform.Time` and `TimeUntilNextWake`, and an optional `time` argument on the `HeadlessWindow` constructor and `HeadlessWindow.OpenOnWarp`.
- A frame drains the Frame Queue, runs the due Wake-ups, then builds. What Wake-ups change is part of that frame and asks the platform for no other. If writes and Wake-ups throw, all still run, the frame is still presented, and one exception or an `AggregateException` reaches the message loop.
- The Wake-ups that are due are taken before any of them runs. One scheduled during that pass for a time that has passed waits for the next frame, so a Wake-up runs at most once a frame and catch-up after a long stall or a large `Step` takes one frame per missed run.
- A Wake-up belongs to the Component that was running when it was created, like a subscription. One created later, such as inside a callback, is not cancelled by unmounting. Scheduling a disposed Wake-up does nothing.
- `HeadlessPlatform.Run` now sleeps instead of spinning, and wakes for a requested frame or the earliest delayed one. With a `ManualTimeProvider`, drive frames with `RunPendingFrames`, because advancing the time does not end that sleep.
- Windows: `Win32Platform.Run` waits on messages and a high-resolution waitable timer. Each window also sets a `WM_TIMER`, which covers modal loops and message loops of the app's own, with the precision of Windows timers. While Wake-ups are pending, each frame re-arms that timer, which allocates nothing.
- A Wake-up whose work opens a modal loop holds back the other Wake-ups until it returns, and changes it made before opening the loop may not be presented until then.
- Verified on the reference machine: the NativeAOT smoke app runs ten Wake-ups 40 ms apart under `Win32Platform.Run`, none early, and uses next to no processor time while it sleeps for one second. A throwaway app with a plain `GetMessageW` loop, which never calls `DispatchPending`, ran ten Wake-ups through `WM_TIMER`, none early and at most about 16 ms late. Dragging or resizing a real window by hand was not tried.
