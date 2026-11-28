# 02: Overlay badge and flash on the taskbar button

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app shows a badge on its taskbar button, such as an unread-message count or an Agent-is-working marker, and can flash the button to ask for attention. Both go through the taskbar service from ticket 01.

- [ ] The taskbar service sets and clears an overlay badge: a count or a marker, with a description that screen readers announce.
- [ ] Badge images are drawn crisply at the taskbar's DPI and follow the system's light or dark mode.
- [ ] The service flashes the taskbar button through `FlashWindowEx`, either a set number of times or until the window is activated.
- [ ] Both report `IsSupported` and are no-ops where unsupported.
- [ ] Tests cover the service through a fake implementation; one manual check on Windows is recorded in this file.
