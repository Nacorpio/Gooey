# Layout and docking: Dock Layout, Dashboard Grid, Drawer, Adaptive Layout and overflow

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 14 of the Component categories in the components spec's Further Notes. It builds on the components spec (Wave 2: Splitter, Expander; Wave 3: Overlays, Menu), the app-shell-and-navigation spec (App Shell, Tab Strip), the window-chrome spec (Custom chrome for torn-off windows), the density and UI Scale specs, and ADR-0024 (one UI thread per window).

## Problem Statement

IDEs, design tools, trading terminals and operations consoles let users arrange their own workspace: panes split, tabbed, auto-hidden, floated and torn off into their own windows, saved as named layouts and restored on the next start. Dashboards let users drag and resize tiles. Smaller apps need panels that slide in from an edge, layouts that adapt to the space they get, and toolbars that move what does not fit into a "more" menu. Gooey has a Splitter, Tabs and the App Shell, but none of these. Every app that needs them would build its own docking system, which is one of the hardest pieces of UI to get right, and the common ones are slow when many panes are open.

## Solution

Seven Components and one Behavior in `Gooey.Components`:

- **Dock Layout**: a document area with tool panes docked around it; splits, tab groups, compass guides, auto-hide, floating panes, torn-off windows and named layouts.
- **Dashboard Grid**: tiles on a grid that users drag and resize.
- **Drawer**: a panel that slides in from an edge, modal or inline.
- **Adaptive Layout**: a size class from the container's width, and an `Adaptive` Component with one Slot per size class.
- **Overflow** Behavior and **Overflow Bar**: items that do not fit move into a "more" Menu by priority.
- **Accordion**: Expanders where one or many are open.
- **Wrap Panel**: a virtualized layout that wraps items onto new lines.

Hidden panes cost nothing per frame, and every layout is data that can be saved, restored and changed through Commands by users and Agents alike.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Foundations | components Waves 2 and 3 | Adaptive Layout, the Overflow Behavior and Overflow Bar, Drawer, Accordion, Wrap Panel |
| 2. Dock Layout in one window | Stage 1, app-shell-and-navigation Stage 2 (Tab Strip) | The layout model, splits, tab groups, compass guides, auto-hide, floating panes in the window, persistence and named layouts, keyboard docking, Commands, the pane switcher |
| 3. Dashboard Grid and tear-off | Stage 2, window-chrome Stage 1 | The Dashboard Grid, torn-off panes in their own OS windows |

Tickets are written for Stage 1 only.

## User Stories

### Dock Layout

1. As an IDE user, I want documents in tab groups in the middle and tool panes around them, so that my workspace looks like the tools I know.
2. As a user, I want to drag a pane and drop it on a compass guide to split, tab or dock it, with a preview of where it lands, so that I arrange my workspace directly.
3. As a user, I want Esc to cancel a drag and put the pane back, so that a wrong drag costs nothing.
4. As a user, I want to auto-hide a tool pane into an edge strip and show it on hover or click, so that I get space back without losing the pane.
5. As a user, I want to float a pane above the layout, so that I can keep it in view while I work elsewhere.
6. As a multi-monitor user, I want to tear a pane off into its own window and put it on another monitor, so that I use all my screens.
7. As a user, I want my layout restored when I start the app again, so that I do not rebuild it every time.
8. As a user, I want named layouts such as "Edit" and "Debug" and a Command to switch between them, so that each task has its workspace.
9. As a user, I want a context menu on each tab with close, close others, close to the right, float and pin, so that I manage tabs quickly.
10. As a user, I want pinned tabs, a dirty indicator, middle-click to close and drag to reorder, so that tabs behave as in other editors.
11. As a keyboard user, I want Ctrl+Tab to switch panes with previews, and a keyboard docking mode with the arrow keys and Enter, so that I never need a mouse to arrange panes.
12. As a user, I want a pane I hid to come back with its scroll position and selection, so that hiding it costs me nothing.
13. As an app developer, I want a heavy pane to unload while hidden, so that a hidden 3D view does not hold its memory.
14. As an Agent author, I want to rearrange the layout through Commands, so that my Agent can set up a workspace for a task.

### Dashboard Grid

15. As a dashboard user, I want to drag and resize tiles that snap to a grid, with other tiles moving out of the way, so that I arrange my dashboard freely.
16. As a keyboard user, I want to move and resize tiles from the keyboard, so that the dashboard is not mouse-only.
17. As a user, I want the dashboard to reflow to fewer columns on a narrow window, so that it stays readable.
18. As a user, I want my dashboard layout saved and restored, so that it is there next time.

### Drawer, Adaptive Layout and overflow

19. As a user, I want a Drawer that slides in from an edge, closes with Esc, a click outside or a swipe, so that side content is one gesture away.
20. As an app developer, I want a Drawer that pushes the content aside instead of covering it, so that it can act as a collapsible side panel.
21. As an app developer, I want a layout that changes by the width of its container, not the window, so that a pane in a Dock Layout adapts to its own space.
22. As an app developer, I want to read the current size class from the Environment, so that any Component can adapt.
23. As a user, I want toolbar items that do not fit to move into a "more" menu, least important first, so that nothing disappears.
24. As an app developer, I want one overflow Behavior shared by toolbars, status bars and breadcrumbs, so that they all behave the same.

### Accordion and Wrap Panel

25. As a user, I want an Accordion where opening one section closes the others, or where many can be open, so that long settings are easy to scan.
26. As a keyboard user, I want arrow keys to move between Accordion headers, so that it works like accordions elsewhere.
27. As an app developer, I want a virtualized Wrap Panel for thousands of items, so that chips and tiles flow without cost.

### Contributors and performance

28. As a contributor, I want scripted drag sequences and a fake settings store, so that docking and persistence are tested deterministically.
29. As an app developer, I want 50 visible panes and 200 hidden tabs to cost 0 bytes per frame, with hidden panes costing nothing, so that a big workspace stays fast.

## Implementation Decisions

### Package

- Everything lives in `Gooey.Components`. NativeAOT trimming removes the Dock Layout from apps that do not use it, so a separate package would gain nothing.

### Dock Layout model

- The Visual Studio model: one document area holding document tab groups, with tool panes docked around it. An app without tool panes is a document area alone, the VS Code model.
- The layout is a tree of splits (rows and columns) and tab groups. Splits resize with the Splitter (components Wave 2); tab groups use the Tab Strip (`docs/specs/app-shell-and-navigation/spec.md`).
- A pane is a document pane or a tool pane. The role decides what happens on close, what is restored, and what can auto-hide.
- Each pane has a stable ID and a factory registered by the app, which rebuilds it from its serializable state.
- The App Shell stays the simple choice; its content region can host a Dock Layout.

### Docking interaction

- A drag starts after a threshold Token. Each tab group shows a compass guide with five targets (left, right, top, bottom and center to join as a tab), plus four outer targets that dock to the edges of the whole layout.
- A translucent preview animates to where the pane will land. Esc cancels the drag and restores the pane.
- Guide size, preview fill and their Motion are Tokens, and the Motion is removed with reduced motion.
- Auto-hide moves a tool pane into an edge strip; it shows on hover or click and hides when focus leaves.
- In Stage 2, floating panes are Overlays inside the window.

### Tabs

- A context menu on each tab: close, close others, close to the right, float, pin.
- Pinned tabs stay at the start; a dirty indicator marks unsaved documents; middle-click closes; drag reorders within and between groups.
- Tabs that do not fit follow the Tab Strip: the strip scrolls and a list button shows every tab.

### Hidden panes

- Background tabs, auto-hidden panes and collapsed sections stay mounted but suspended: no layout, no drawing, and their Signal updates are queued until shown. A hidden pane costs 0 per frame and keeps its state, such as scroll position and selection.
- A pane can opt into unloading while hidden through a Policy; it is rebuilt from its state when shown.

### Persistence

- The layout is data: the tree, sizes, pane IDs and pane state, serialized with source-generated JSON and stored per user through the settings store.
- Named layouts switch through a Command. A version field allows migrations.
- A stored pane that no longer exists is dropped quietly and logged.

### Commands, keyboard and Automation

- Commands: `dock.float`, `dock.dock`, `dock.close`, `dock.autoHide`, `dock.moveToGroup`, `dock.layout.save` and `dock.layout.switch`.
- Ctrl+Tab opens a pane switcher with previews. A keyboard docking mode moves a pane with the arrow keys onto the docking targets, and Enter drops it.
- Every pane appears in the Automation Tree, and Agents rearrange the layout through the same Commands (ADR-0008).

### Tear-off windows (Stage 3)

- Each window has its own UI thread (ADR-0024), so a pane's Elements cannot move between windows. A torn-off pane is remounted in the new window from its state and pane ID; dragging a pane between windows uses the same remount.
- App data reaches the pane through Signals, which are thread-safe (ADR-0017).
- A torn-off window uses Custom chrome with a compact Title Bar (`docs/specs/window-chrome/spec.md`) and is owned by the main window, so it minimizes with it. Closing the main window closes every torn-off window.
- It reopens on the same monitor and position, moved back on screen if that monitor is gone.

### Dashboard Grid (Stage 3)

- The column count is a Token. Tiles snap to cells, drag and resize; tiles they hit move down (gridstack-style) and gaps fill upward.
- Tiles move and resize from the keyboard.
- The column count follows the size class from Adaptive Layout.
- The layout is persisted like the Dock Layout. Each tile has a header Slot with a menu.

### Drawer

- Modal: an Overlay with a scrim and a focus trap, closed by Esc, a click outside or a swipe on touch.
- Inline: pushes the content aside or overlaps it, without a scrim.
- Any edge; start and end follow right-to-left. Size and Motion are Tokens, and the Motion is removed with reduced motion.

### Adaptive Layout

- Size classes come from the container's width, not the window's: compact, medium and expanded, with thresholds as Tokens.
- The current size class is an Environment value any Component reads; it changes only when a threshold is crossed.
- `Adaptive` takes one Slot per size class; children shared between Slots are not remounted when the size class changes.

### Overflow

- A public Behavior: it measures items, ranks them by priority, and moves those that do not fit into a "more" Menu.
- The Overflow Bar is the plain Component on it. The Toolbar and Command Bar (`docs/specs/commands-and-menus/spec.md`), and the Status Bar and Breadcrumb (`docs/specs/app-shell-and-navigation/spec.md`) reuse it. The Tab Strip keeps its own overflow (scrolling and a list button), which suits open documents better.

### Accordion and Wrap Panel

- Accordion: a group of Expanders in one-open or many-open mode; arrow keys move between headers (the WAI-ARIA accordion pattern); height changes animate with a Motion Token.
- Wrap Panel: virtualized; items of one uniform size or measured one by one. Chip Group and the Item Grid (`docs/specs/collections-and-boards/spec.md`) will reuse it.

### Glossary

- `CONTEXT.md` gains a Layout section with Dock Layout, Document Area, Tool Pane, Tab Group, Compass Guide, Named Layout, Dashboard Grid, Drawer, Size Class and Overflow.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: drawn pixels, the layout tree, stored layouts, Commands, Automation values and allocations.
- **The headless window in `Gooey.Testing`** with the recording backend is the main seam.
- **Scripted drag sequences** of Input Events drive docking, resizing and tile moves.
- **A fake settings store** checks saving, restoring, migrating and dropping missing panes.
- **The Animation Clock is stepped by hand** for previews, Drawers and Accordions.
- **Golden images** (WARP) for each Density, right-to-left, light, dark and high contrast.
- **Automation Tree assertions** for panes, tabs, Accordion headers and the Drawer's focus trap.
- **Scenarios** (ADR-0012), each with a p99 frame time under 8 ms:
  - A Dock Layout with 50 visible panes and 200 hidden tabs, at 0 bytes allocated per frame; hidden panes add 0 cost.
  - Dragging a Splitter with 20 visible panes.
  - A Dashboard Grid of 100 tiles updating live.
  - Crossing a size-class boundary does not remount shared children.
- **No test-only hooks.**

## Out of Scope

- Masonry, Carousel and Sticky Section Headers: possible later additions to this category.
- Docking across separate processes.
- Saving layouts to a server: apps replace the settings store.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- The Agents spec's views (`docs/specs/agents/spec.md`) are natural tool panes of a Dock Layout.
- The settings store is `ISettingsStore` from the settings-and-preferences spec (`docs/specs/settings-and-preferences/spec.md`), with its scopes, policy locks and migration.
- Docking drags keep their own implementation until Stage 3 of `docs/specs/collections-and-boards/spec.md`, which moves them onto the shared drag-and-drop model (Drag Session, Drop Target).
