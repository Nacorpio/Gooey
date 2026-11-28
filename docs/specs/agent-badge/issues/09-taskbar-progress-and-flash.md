# 09: Taskbar progress and flash

Status: ready-for-agent
Type: task
Blocked by: 03, desktop-integration 01 (taskbar progress) and 02 (overlay badge and flash)

**What to build:** the user notices Agent progress and waiting confirmations even when the window is minimized or covered.

- [ ] The taskbar button shows the session's progress, paused while the Agent is paused and in error when a step fails.
- [ ] The taskbar button flashes while a step waits for confirmation, until the window is activated.
- [ ] Neither carries message text (ADR-0011).
- [ ] Tests use a fake taskbar service.
