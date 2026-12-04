# 22: Hot Reload a changed Component

Status: resolved
Type: task
Blocked by: 16, 18

**What to build:** a developer edits a Component while a debug build runs, and the window shows the change without a restart, through .NET Hot Reload (ADR-0018).

- [x] After a code update, the affected Components are unmounted and mounted again with the same props, and the window presents the result.
- [x] App state held in Signals outside the changed Component survives the reload.
- [x] Cleanup of the replaced Components runs, so reloading repeatedly leaves no extra Elements, subscriptions or wake-ups.
- [x] A Component that throws after an update leaves the app running and reports the error; the next successful update recovers.
- [x] A release build and a NativeAOT publish contain no Hot Reload cost: no extra bookkeeping per Element or per frame.
- [x] Tests trigger the update path directly in a headless window; one manual check with a running debug build is recorded in this file.
- [x] The guide on developer tools in `docs/humans/` describes Hot Reload and what survives it.

## Comments

- Public API: the static class `HotReload` (`IsSupported`, `Strategy`, the `Failed` event and `UpdateApplication(Type[]?)`, which .NET finds through `MetadataUpdateHandlerAttribute`), the record `HotReloadFailure`, the Strategy `IHotReloadStrategy` and its default `DeclaringTypeHotReloadStrategy`.
- A Component is mounted again into the Element it returned, which is emptied first, so the app's handle, a parent's handle and the child's place in a Signal Collection stay valid.
- Affected: the Components declared in the changed types. A changed type that declares no mounted Component, or unknown types, affects every Component. A type that declares Components and also holds helpers that other types' Components call updates only its own Components; set another Strategy where that matters.
- Lost on reload: state the Component creates in its setup, and Elements and Bindings that other code gave its Element after the Component returned, unless that code runs again.
- Wake-ups (ticket 21) did not exist when this was built, so the "no extra wake-ups" part of the third criterion is not tested. A reload unmounts through the same path as `Remove`, so it cancels whatever unmounting cancels. After both are merged, add a test that reloads a Component that schedules a wake-up. Wake-ups kept per Element rather than per Component must also end in `ElementStore.Clear`, which both removal and reload call.
- Errors are caught only while Components are mounted again. A broken Component that runs later, for example for an item inserted into a Signal Collection afterwards, throws to the writer as any mount does. When every Component is mounted again, one broken item Component leaves the whole collection's Group empty until the next update; when only the item's type changed, only the broken children are empty.
- Release and NativeAOT: `HotReload.IsSupported` follows `MetadataUpdaterSupport`, which the SDK sets to `false` outside `Debug`; it is `false` in a Release build even when the runtime accepts updates (checked with `DOTNET_MODIFIABLE_ASSEMBLIES=debug`). `eng/Test-HotReloadTrimmed.ps1`, now a CI step, publishes the smoke app with NativeAOT and reads the native map: none of the 9 Hot Reload methods it looks for are there, and all are in a control publish with `-p:MetadataUpdaterSupport=true`. No column was added to the Element store and nothing runs per frame; a Release build keeps a few unused fields per window.
- A debug build keeps a record for each mounted Component, which holds its delegate, props and Environment until it is unmounted. The test project sets `MetadataUpdaterSupport` so the tests also run in Release, as CI runs them.
- Manual check, 2026-12-04, Windows 10: a throwaway app (not in the repository) referencing this source ran under `dotnet watch` (SDK 11.0.100-rc.1) with a real Direct3D 12 window, a Component and a Signal owned by `Main` that a background thread wrote twice a second; the window was captured with `PrintWindow`. One process throughout, and `dotnet watch` logged that it invoked `Gooey.HotReload.UpdateApplication`:
  1. Start: a blue card, "Version one", "App Signal: 7".
  2. Edited the title and color in the Component: the cleanup ran, the card turned green with "Version two, edited live", and the Signal went on counting ("App Signal: 39").
  3. Added a `throw` to the Component: `HotReload.Failed` reported `InvalidOperationException: broken on purpose`, the window showed no card and the app kept running.
  4. Replaced the `throw` with another line of text: the card came back with the new text and "App Signal: 123".
