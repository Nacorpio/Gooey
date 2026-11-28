---
status: accepted
---

# Popups are Overlays by default

Menus, dropdowns, tooltips and other popups are drawn as Overlays inside their window by default: they are fast, follow the Theme exactly, and work in fullscreen games. When a popup does not fit inside its window, for example a dropdown near the bottom edge of a small window, it moves into a borderless operating system window instead of being cut off. Always using separate operating system windows was rejected because they are slower to open, harder to theme exactly, and do not work in exclusive fullscreen; always drawing inside the window was rejected because popups would be clipped by small windows.

## Consequences

- The Overlay layer is a public part of the layout protocol (ADR-0019), so Extensions can build their own popups with the same behavior as the built-in ones (ADR-0004).
- Popups appear in the Automation Tree (ADR-0008) in both forms, so screen readers and Agents see the same popup whether it is an Overlay or a separate window.
- Popup Animations (ADR-0009) must work in both forms.
