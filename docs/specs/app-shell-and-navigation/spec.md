# App shell and navigation: App Shell, Navigator, Navigation View, Status Bar, Tab Strip, Breadcrumb and Pager

Status: ready-for-agent

Grilled with the author on 2026-11-28 in one round; every recommendation was accepted. This is the fifth Component category spec listed in the components spec's Further Notes. It builds on the components spec (Waves 1 to 3, including Splitter and Tabs), the window-chrome spec (the Title Bar and Extended mode), the commands-and-menus spec (menus for overflow and tab Context Menus) and the data-views spec (the remote data source the Pager pages).

## Problem Statement

Every desktop app has the same frame: a Title Bar, a sidebar to move between sections, the content, sometimes a details pane, and a Status Bar at the bottom; document apps add tabs, file apps add a breadcrumb, and data apps add paging. Gooey has the Title Bar (Window Chrome) but nothing else in that frame. Apps would each build a sidebar that does not collapse on narrow windows, navigation without Back and Forward, tabs without Ctrl+Tab or unsaved markers, and a Status Bar whose items are not announced or overflow badly. Without one navigation model, the sidebar, tabs and breadcrumb disagree about where the user is.

## Solution

A **Navigator** service holds routes, history and the current route, and every navigation Component is a view of it. In `Gooey.Components`:

- **App Shell**: an optional layout with Title Bar, Navigation, Content, Details Pane and Status Bar regions and resizable, collapsible panes.
- **Navigation View**: a sidebar bound to Navigator routes that collapses to an icon rail and then to an overlay on narrow windows.
- **Status Bar**: the strip at the bottom with Slots, live items and overflow by priority.
- **Tab Strip**: document tabs, separate from the Wave 2 Tabs.
- **Breadcrumb** and **Pager**.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Shell and navigation | core-framework 06 and 08 (Commands, Key Bindings), components Wave 1, components Wave 2 (Splitter), window-chrome Stage 1 | Navigator, Navigation View, Status Bar, App Shell, Automation, Scenario |
| 2. Tab Strip | Stage 1, commands-and-menus Stage 1 | The Tab Strip, including tabs in the Title Bar |
| 3. Breadcrumb and Pager | Stage 1, commands-and-menus Stage 1 | Breadcrumb, Pager |

Tickets are written for Stage 1 only.

## User Stories

### Navigating

1. As an app developer, I want to declare my app's routes as data and navigate with Commands, so that buttons, Key Bindings, links and Agents all navigate the same way.
2. As a user, I want Back and Forward with Alt+Left, Alt+Right and the mouse's side buttons, so that the app navigates like a browser.
3. As an app developer, I want to replace the navigation history, so that I can keep deep links or a history per tab.
4. As an app developer, I want the current route as a Signal, so that every part of my UI follows it.

### Navigation View

5. As a user, I want a sidebar with icons, labels, sections and nested items, so that I can reach every part of the app.
6. As a chat app user, I want unread counts on sidebar items, so that I see where new activity is.
7. As a user, I want the sidebar's selection to follow where I am, even when I navigate another way, so that it never lies.
8. As a user on a narrow window, I want the sidebar to shrink to icons and then to a menu button with an overlay, so that the content keeps its space.
9. As a keyboard user, I want arrows to move, Enter to navigate, and Right and Left to expand and collapse sections, so that I navigate without a mouse.

### App Shell

10. As an app developer, I want a ready layout with Title Bar, Navigation, Content, Details Pane and Status Bar regions, so that I start with a standard app frame.
11. As a user, I want to resize and collapse the sidebar and the details pane, and have the app remember it, so that the layout fits how I work.
12. As an app developer, I want to skip the App Shell and arrange the parts myself, so that unusual layouts are possible.

### Status Bar

13. As a user, I want a Status Bar with information on the left, center and right, such as sync state, line and column, or a progress bar, so that I see the app's state at a glance.
14. As a user, I want to click Status Bar items to act, such as opening sync details, so that the Status Bar is useful, not just informative.
15. As a user on a narrow window, I want the least important Status Bar items to move into an overflow first, so that the important ones stay visible.
16. As a screen reader user, I want important Status Bar changes announced, but not every cursor move, so that I stay informed without noise.
17. As an app developer, I want the Status Bar to follow Density and to be styled like the Title Bar, so that the window's frame looks consistent.

### Tab Strip

18. As a user, I want document tabs with an icon, title, close button and an unsaved dot, and pinned tabs, so that I manage many open documents.
19. As a user, I want to reorder tabs by dragging, close them with a middle-click, and see all of them from a list when they overflow, so that many tabs stay manageable.
20. As a keyboard user, I want Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+W and Ctrl+1 to Ctrl+9, so that I switch and close tabs quickly.
21. As a user, I want a tab Context Menu with close, close others, close to the right and pin, so that I tidy tabs in one step.
22. As an app developer, I want tabs in the Title Bar, with empty space still dragging the window, so that my app looks like a modern browser or editor.

### Breadcrumb and Pager

23. As a user, I want a breadcrumb of where I am, with long paths collapsed into "…" and each separator opening a menu of siblings, so that I move up and across quickly.
24. As a user, I want to click a breadcrumb's empty area to type a path, so that I can jump directly.
25. As a user, I want a Pager with page numbers, first, previous, next and last, a page size and a "51–100 of 2,340" readout, or a "Load more" button, so that I move through large results.

### Accessibility, Agents and contributors

26. As a screen reader user, I want the sidebar, tabs and Status Bar exposed with their roles, and route changes announced, so that I know where I am.
27. As an Agent author, I want to navigate, go back and switch tabs through Commands, so that my Agent moves through the app the way a user does.
28. As a contributor, I want a Scenario of an App Shell with a thousand sidebar items whose badges update constantly, so that a busy frame costs nothing per frame.

## Implementation Decisions

### Navigator

- Routes are data. The current route is a Signal.
- Commands (ADR-0010): `nav.go(route)`, `nav.back`, `nav.forward`. Back and Forward are bound to Alt+Left, Alt+Right and mouse buttons 4 and 5 as default Key Bindings.
- History is a public Strategy, so apps can keep deep links or a history per tab.

### Navigation View

- Items have an icon, a label, optional sections, nested children and a Badge (components Wave 1). Items bind to Navigator routes, and the selection follows the current route.
- At width thresholds set by Tokens it collapses to an icon rail, then to an overlay opened by a menu button; focus moves into the overlay and back on close.
- Keyboard: arrows move, Enter navigates, Right and Left expand and collapse.

### App Shell

- An optional layout Component with Title Bar, Navigation, Content, Details Pane and Status Bar regions.
- The Navigation pane and the Details Pane resize with the Splitter and collapse; their sizes and collapsed states are stored per user through the settings store.
- Uses Extended Chrome Mode by default (`docs/specs/window-chrome/spec.md`).

### Status Bar

- Leading, Center and Trailing Slots. Items are text, Icon Buttons, progress or Badges, and can run Commands.
- Items fold into an overflow by priority, through the Overflow Behavior of the layout-and-docking spec (`docs/specs/layout-and-docking/spec.md`). Until commands-and-menus Stage 1 exists, overflowed items are hidden and kept in the Automation Tree; afterwards they appear in an overflow menu.
- Items marked as live regions are announced politely; other changes are not.
- Follows Density; its height is a Token; its alignment uses the same Style properties as the Title Bar.

### Tab Strip (Stage 2)

- Document tabs, separate from the Wave 2 Tabs, which stay for switching between a few fixed panels.
- Tabs have an icon, a title, a close button and an unsaved dot; tabs can be pinned.
- Drag to reorder, middle-click to close; on overflow the strip scrolls and a list button shows every tab.
- Ctrl+Tab and Ctrl+Shift+Tab switch, Ctrl+W closes, Ctrl+1 to Ctrl+9 jump; all are Key Bindings to Commands.
- A Context Menu offers close, close others, close to the right and pin (`docs/specs/commands-and-menus/spec.md`).
- It can sit in the Title Bar's Leading Slot, where empty space stays a drag area. Tearing tabs off into new windows is out of scope, as in the window-chrome spec.

### Breadcrumb (Stage 3)

- Path segments; when space runs out the middle segments collapse into an "…" menu.
- Each separator opens a menu of the segment's siblings.
- An optional edit mode turns the breadcrumb into a Text Box when its empty area is clicked.
- Keyboard navigation across segments.

### Pager (Stage 3)

- Page numbers with ellipses; first, previous, next and last; a page-size Select; a range readout such as "51–100 of 2,340".
- A "Load more" variant.
- Works with the Data Grid's remote source (`docs/specs/data-views/spec.md`).

### Automation and Agents

- Roles: `navigation` for the Navigation View, `tree` for nested items, `tablist` and `tab` for the Tab Strip, `status` for the Status Bar (ADR-0008). Route changes are announced.
- Agents navigate through the Navigator Commands and switch tabs through the tab Commands.

### Package

- Everything lives in `Gooey.Components`.

### Glossary

- `CONTEXT.md` gains a Navigation section with App Shell, Navigator, Route, Navigation View, Status Bar, Tab Strip, Breadcrumb and Pager.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the current route, the history, which item is selected, which items are visible or overflowed, announcements and allocations.
- **The headless window in `Gooey.Testing`** is the main seam. Mouse buttons 4 and 5 and keys go through the public input path, and width changes drive the Navigation View's thresholds.
- **A fake history**, supplied through the Navigator's Strategy, and **a fake settings store** for pane sizes and states.
- **Golden images** (WARP) of each region and state, each Density, right-to-left, light, dark and high contrast.
- **Automation Tree assertions** for roles and route announcements.
- **Scenario** (ADR-0012): an App Shell with 1,000 Navigation View items whose Badges update 100 times a second, plus live Status Bar items, at a p99 frame time under 8 ms and 0 bytes allocated per frame.
- **No test-only hooks.**

## Out of Scope

- Tearing tabs off into new windows: a later spec.
- Docking and floating panes, as in IDEs.
- URL routing for web targets.
- Multi-window navigation state.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- The Wave 2 Tabs remain the Component for a few fixed panels; the Tab Strip is for open documents.
- Apps that let users arrange panes host a Dock Layout (`docs/specs/layout-and-docking/spec.md`) in the App Shell's content region; its tab groups use the Tab Strip.
- The settings store is `ISettingsStore` from the settings-and-preferences spec (`docs/specs/settings-and-preferences/spec.md`), with its scopes, policy locks and migration.
- Tab Strip drag reordering moves onto the shared drag-and-drop model (Drag Session, Drop Target, Reorderable) in Stage 3 of `docs/specs/collections-and-boards/spec.md`.
- The region called Inspector in earlier drafts is the Details Pane; the name Inspector belongs to the developer tool (`docs/specs/review-and-inspection/spec.md`).
- Live Status Bar items can use the Status Indicator, Animated Number and Live Value of `docs/specs/monitoring-and-live-status/spec.md`.
- The Mini Player of `docs/specs/media-and-audio/spec.md` sits in an App Shell Slot by default, and its Recording Indicator appears in the Status Bar while the recorder is out of view.
