# Desktop Integration: use the operating system's own features, starting with Windows

Requested by the author on 2026-11-28: "I want the framework to integrate with features of the Windows API, such as the task bar."

## What

Gooey apps should feel native on Windows by using the features of the Windows shell and Win32 APIs, not only by drawing their own UI. Each feature is exposed through a platform-neutral service in the core package, implemented in `Gooey.Platform.Windows` (ADR-0016, ADR-0021), and reports whether it is supported, so the same app code runs on macOS and Linux later with each platform's equivalent or a no-op.

## Features, by priority

### Taskbar (first)

- **Progress** on the taskbar button (normal, paused, error, indeterminate), through `ITaskbarList3`. A long Agent session or file transfer shows progress even when the window is minimized; the Agent Badge can drive it.
- **Overlay icon** (badge) on the taskbar button, for example an unread-message count or an Agent-is-working marker.
- **Flash** the taskbar button to ask for attention (`FlashWindowEx`).
- **Thumbnail toolbar** buttons in the taskbar preview (up to seven), each bound to a Command (ADR-0010), for example play and pause, or stop Agent.
- **Jump List**: recent and pinned items (recent chats) and tasks, each bound to a Command so the app opens and runs it.

### Notifications

- **Toast notifications** with actions and inline reply, each action bound to a Command. Needs an app user model ID and a COM activator; under NativeAOT this uses source-generated COM (`ComWrappers`), which must be probed first like HarfBuzz was.
- **Notification area (tray) icon** with a menu built from Gooey Components and Commands.

### Window appearance and behavior

- **Mica, Acrylic and dark title bar** through `DwmSetWindowAttribute` on Windows 11, falling back gracefully on Windows 10 (ADR-0016).
- **Follow the system**: light and dark mode, accent color, high contrast and text scaling feed the Theme Variant and Tokens (ADR-0014).
- **Snap Layouts and Window Chrome** as already decided in ADR-0015, specified in `docs/specs/window-chrome/spec.md`.
- **Per-monitor DPI** (Per-Monitor V2) and correct handling of monitors with different refresh rates. The Chat List spike found that a 144 Hz plus 60 Hz setup disturbs frame pacing, so this needs its own Scenario.

### Input and text

- **Text Services Framework** for IME, the touch keyboard, dictation and the emoji panel (Win + .).
- **Pen and touch** through pointer messages, including pressure and inking.
- **Global hotkeys** registered as Key Bindings to Commands.

### Shell and system

- **File drag and drop** with the shell, and the **clipboard** with rich formats and image data.
- **Share** through the Windows share sheet.
- **Protocol and file associations** (open `gooey-app://chat/42` in the running app) and single-instance activation.
- **Start with Windows** registration.
- **Power and session events**: battery saver, display off, session lock. The frame loop already sleeps when idle (ADR-0007); on battery it can also lower Continuous-mode frame rates.
- **UI Automation provider** as the platform bridge of the Automation Tree (ADR-0008).

## Design rules

- **Commands everywhere.** Every place where the operating system lets the user trigger something (thumbnail buttons, Jump List tasks, toast actions, tray menus, global hotkeys) invokes a Gooey Command, so the same feature is reachable from the keyboard, the UI, the taskbar and Agents.
- **Overridable.** Each service is an interface read from the Environment, so apps and Extensions can replace or extend it, for example to add a Jump List category.
- **No per-frame cost.** Integration calls happen on state changes, never per frame (ADR-0005).
- **Capability checks, not version checks.** Code asks `IsSupported`, so the app degrades gracefully on older Windows versions and on other platforms.

## Planned API sketch

```csharp
// Planned API.
var taskbar = context.Environment.Get<ITaskbar>();
taskbar.SetProgress(TaskbarProgress.Normal, value: 0.42);
taskbar.SetBadge(Badge.Count(3), description: "3 unread messages");
taskbar.ThumbnailButtons = [new(Icons.Stop, "Stop Agent", Commands.Agent.Stop)];

var jumpList = context.Environment.Get<IJumpList>();
jumpList.Recent.Add(new("Design review", Commands.Chat.Open, new OpenChat(42)));
```

## Decisions (2026-11-28)

- **First Windows release:** taskbar progress, overlay badge, flash, system theme following, and per-monitor DPI.
- **Toast notifications are postponed** past version 1: their app identity, COM activation and NativeAOT probe are not worth the work yet. Revisit with packaging (MSIX).

## Tickets and what comes later (2026-11-28)

The first Windows release is ticketed under `issues/`: taskbar progress (which sets the platform service pattern), overlay badge and flash, system theme following, per-monitor DPI, and the mixed refresh-rate Scenario.

These are ticketed when they become next, each with its blockers:

- Mica and Acrylic backdrops, with a fallback on Windows 10 (after system theme following).
- Thumbnail toolbar buttons bound to Commands (after taskbar progress and the Command registry).
- Single-instance activation, and protocol and file associations (after the Command registry).
- Jump List of recent, pinned and task items bound to Commands (after single-instance activation).
- Tray icon with a menu built from Components (after the Overlay layer and the `components` spec).
- Global hotkeys as Key Bindings (after Key Bindings as data).
- Shell drag and drop, and a rich clipboard with image data (after core input and text editing). Shell drags bridge to the in-app Drag Payload formats of `docs/specs/collections-and-boards/spec.md` in its Stage 3.
- Share sheet, and start with Windows (after taskbar progress).
- Power and session events, lowering Continuous-mode frame rates on battery (after core Animation).
- Pen and touch through pointer messages, with pressure (after core input).

Owned by other specs: Text Services Framework and IME belong to the core text editing milestone, the UI Automation provider to core milestone M7, and Snap Layouts and Window Chrome to ADR-0015 and the window-chrome spec.
