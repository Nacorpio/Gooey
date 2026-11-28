# Alerts and feedback: Info Bar, Skeleton, Empty State, Message Box and Notification Center

Status: ready-for-agent

Grilled with the author on 2026-11-28 in one round; every recommendation was accepted. This is the sixth Component category spec written from the list in the components spec's Further Notes (number 7 there). It builds on the components spec (Wave 1, the Wave 3 Dialog, Popover and Toast), the core framework spec (Animation Clock, Commands, Command Risk, Automation), the window-chrome spec (placement below the Title Bar), the identity-and-reactions spec (the Avatar skeleton) and the desktop-integration spec (operating system notifications).

## Problem Statement

Apps constantly tell users what is happening: something failed, the connection dropped, data is loading, a list is empty, an action needs confirmation, something happened while they were away. Gooey has Toasts (Wave 3) and progress indicators (Wave 1), but nothing for the rest. Apps would each build banners that disappear before they are read, loading spinners where a skeleton of the real layout would feel faster, skeletons that flash for 50 ms on fast loads, blank screens instead of helpful empty states, message boxes that do not follow Windows conventions or cannot appear before a window exists, and no history of past notifications. A confirmation dialog for a risky Command is also a security boundary that an Agent must not be able to click through.

## Solution

Five Components in `Gooey.Components`:

- **Info Bar**: a banner with a severity, inline or below the Title Bar, that stays until dismissed.
- **Skeleton**: placeholder shapes, and skeleton Visuals declared by Components, with one shared shimmer and timing that never flashes.
- **Empty State**: what a region shows when it has nothing to show, in five ready variants.
- **Message Box**: a modal question with platform conventions, falling back to the native TaskDialog, and protected against Agents when it confirms a risky Command.
- **Notification Center**: a history of notifications with unread counts and do not disturb.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Inline feedback | components Wave 1, core M6 (Animation) | Info Bar, Skeleton, Empty State, Automation, the loading Scenario |
| 2. Message Box | Stage 1, components Wave 3 (Dialog) | The Message Box and its TaskDialog presenter |
| 3. Notification Center | Stage 2, components Wave 3 (Popover, Toast) | The Notification Center, do not disturb, mirroring to operating system notifications |

Tickets are written for Stage 1 only.

## User Stories

### Info Bar

1. As a user, I want important messages, such as "You are offline", shown in a banner that stays until I dismiss it or the problem is solved, so that I do not miss them.
2. As a user, I want each banner's severity clear from its icon and color, so that I know how serious it is.
3. As a user, I want actions in the banner, such as "Retry" or "Sign in", so that I can fix the problem right there.
4. As an app developer, I want banners inline at the top of a region or app-wide below the Title Bar, with an optional progress bar, so that I place them where they belong.
5. As a screen reader user, I want banners announced politely, and errors assertively, so that I hear them at the right urgency.

### Skeleton

6. As a user, I want loading content shown as a skeleton of the real layout, so that the app feels faster and nothing jumps when data arrives.
7. As a user, I want no skeleton at all when data loads quickly, and no flicker when it loads just slowly enough to show one, so that loading never looks glitchy.
8. As an app developer, I want Components such as Avatars, Chat List rows and Data Grid rows to provide their own skeletons, so that loading screens match without extra work.
9. As a user with reduced motion turned on, I want skeletons without the shimmer, so that the app respects my setting.
10. As a screen reader user, I want loading regions reported as busy, so that I know content is coming.

### Empty State

11. As a user, I want an empty list or search to explain why it is empty and what I can do, so that I am not left with a blank area.
12. As an app developer, I want ready variants for no data, no results, error, offline and no permission, with text and icons I can override, so that I handle every empty case consistently.
13. As an app developer, I want to put an illustration in an Empty State, so that it matches my brand.

### Message Box

14. As an app developer, I want `MessageBox.ShowAsync` to ask a question and return the answer and the "Don't ask again" state, so that simple confirmations take one line.
15. As a user, I want buttons labeled with what they do, such as "Save" and "Don't save", and Esc to cancel, so that I answer without reading twice.
16. As a user, I want the system sound for each severity, so that the app sounds like Windows.
17. As a user, I want to copy a message box's text with Ctrl+C and expand its details, so that I can report a problem.
18. As an app developer, I want a message box even before my first window exists, so that I can report startup failures.
19. As a user, I want a confirmation for a risky action to be answerable only by me, never by an Agent, so that Agents cannot approve their own risky actions.

### Notification Center

20. As a user, I want a list of past notifications grouped by source and time, with an unread count, so that I catch up on what I missed.
21. As a user, I want to mark notifications read, clear them and act on them, so that the list stays useful.
22. As a user, I want a do not disturb mode that holds back Toasts, so that I can focus.
23. As an app developer, I want to store notifications in my own store and mirror them to Windows notifications, so that history survives restarts and reaches users outside the app.

### Contributors

24. As a contributor, I want the Animation Clock stepped by hand in tests, so that shimmer and skeleton timing are tested exactly.
25. As a contributor, I want a Scenario of a long Chat List loading pages with skeleton rows, so that loading costs nothing per frame.

## Implementation Decisions

### Info Bar

- A severity (info, success, warning, error) with its own icon and color, a title, a message, actions that are Commands, an optional progress bar and a close button.
- Placed inline at the top of a region, or app-wide below the Title Bar in every Chrome Mode (`docs/specs/window-chrome/spec.md`).
- Never dismisses itself. Several Info Bars stack, newest on top.
- Announced politely; errors are announced assertively.

### Skeleton

- Generic shapes: text lines, circles and rectangles.
- Components can declare a skeleton Visual, so a loading screen matches the real layout. The Avatar skeleton (`docs/specs/identity-and-reactions/spec.md`) is the first; Chat List and Data Grid rows follow in their specs.
- One shared shimmer: a single gradient offset animated through the Animation Clock (ADR-0007), used by every Skeleton on screen. With reduced motion the shimmer is off.
- Timing Tokens: a skeleton appears only after a show delay (300 ms by default) and, once shown, stays for a minimum time (500 ms by default).
- The loading region reports itself as busy in the Automation Tree.

### Empty State

- An illustration Slot, a title, a description, and primary and secondary actions that are Commands.
- Variants: no data, no results, error, offline and no permission, each with default text and icon that apps can override.
- The illustration can be a Vector Image once vector Stage 2 exists.

### Message Box (Stage 2)

- `MessageBox.ShowAsync(options)` returns a result struct with the chosen button and the "Don't ask again" state.
- Severity icon (info, warning, error, question), message, optional details in an Expander, standard button sets (OK, OK and Cancel, Yes and No, Yes, No and Cancel) or custom buttons that return IDs; verb labels are recommended. Ctrl+C copies the text.
- Esc maps to Cancel or No when present, and to OK when OK is the only button. Each severity plays its system sound (`MessageBeep`). The Message Box is modal to its owner window.
- A public presenter Strategy shows it; the built-in presenter is a Dialog (components Wave 3). When no Gooey window exists, or the app asks for native, a presenter in `Gooey.Platform.Windows` uses `TaskDialogIndirect`.
- A Message Box raised as a Command Risk confirmation (ADR-0010) can be answered only by the user: Agent input to it is refused and recorded in the audit trail. Agents may answer other Message Boxes through Automation.

### Notification Center (Stage 3)

- Past notifications, from Toast history and the app, grouped by source and time, with an unread Badge.
- Mark read, clear, and actions that are Commands.
- Storage through a public store Strategy.
- A do not disturb toggle holds back Toasts.
- Optional mirroring to operating system notifications through the desktop-integration spec.

### Package

- All five Components live in `Gooey.Components`. The TaskDialog presenter lives in `Gooey.Platform.Windows`.

### Glossary

- `CONTEXT.md` gains a Feedback section with Info Bar, Skeleton, Empty State, Message Box and Notification Center.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: what is shown and when, announcements, the busy state, Command results and allocations.
- **The headless window in `Gooey.Testing`** is the main seam, with the Animation Clock stepped by hand for the shimmer and the timing Tokens.
- **A fake presenter** through the Message Box Strategy tests Stage 2 without a Dialog or TaskDialog.
- **Golden images** (WARP) of every severity, every Empty State variant and every skeleton shape, each Density, light, dark and high contrast, right-to-left, and with reduced motion.
- **Automation Tree assertions** for announcements and the busy state.
- **Scenario** (ADR-0012): a Chat List of 100,000 messages loading pages with skeleton rows shimmering, with one Animation, 0 bytes allocated per frame and a p99 frame time under 8 ms.
- **No test-only hooks.**

## Out of Scope

- Operating system notifications themselves: the desktop-integration spec.
- Toasts: components Wave 3.
- Onboarding tours and coach marks: a later spec.
- Inline field validation: the forms-and-flows spec.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- Stage 1 needs only Wave 1 and Animation, so it can ship before the other category specs' first stages and serve their loading and empty screens.
- Mentions in comments (`docs/specs/collaboration/spec.md`) raise events that apps can route into the Notification Center.
