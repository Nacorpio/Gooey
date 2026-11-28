# Collections and boards: drag and drop, reordering, the Item Grid and the Kanban Board

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 18 of the Component categories in the components spec's Further Notes. It also defines the in-app drag-and-drop model that Docking, the Tab Strip and shell drag and drop will share. It builds on the core framework spec (Signal Collections, virtualized layout, Commands, Automation), the components spec (Behaviors, List Box, Tree View, Live Region), the layout-and-docking spec (Wrap Panel), the alerts-and-feedback spec (Info Bar) and ADR-0010 (generated schemas).

## Problem Statement

File managers, photo libraries, asset browsers, task trackers, playlists and agent dashboards all show collections that users browse as tiles, reorder by dragging and move between lists or columns. Gooey has a Draggable Behavior and a List Box, but no shared model for dropping: Docking and the Tab Strip each define their own drag, and nothing says how a drop is accepted, how it is shown, how the app confirms or refuses it, or how a keyboard or screen reader user does the same move. Without one model, every collection Component would invent its own drag, its own keyboard alternative and its own Automation, and none would work with the others.

## Solution

- An **in-app drag-and-drop model** in `Gooey.Components`: a **Drag Session** carrying a typed **Drag Payload**, a **Drop Target** Behavior with accept rules and Effects, an insertion indicator, auto-scroll near edges, a drag preview in an Overlay, and Esc to cancel.
- A **Reorderable** Behavior that List Box, Item Grid and Tree View use to reorder items and move them between collections.
- A **Move Handler**: moves are shown at once and confirmed or refused by the app, with an animated rollback on refusal.
- Keyboard reordering for everyone: Alt+Arrow moves an item, and a grab mode moves it step by step with announcements.
- Three Components:
  - **Item Grid**: a virtualized grid of tiles, with groups, zoom and marquee selection.
  - **Sortable List**: a List Box preset with drag handles and reordering on.
  - **Kanban Board**: columns of cards that users move between columns.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Drag and reorder | components Waves 1 to 3, layout-and-docking ticket 05 (Wrap Panel), alerts-and-feedback Stage 1 | The drag-and-drop model, Drop Target, Reorderable, the Move Handler, keyboard reordering, Sortable List, Item Grid with groups, zoom and marquee selection |
| 2. Kanban Board | Stage 1 | Columns and cards, column reorder, collapse, quick add, WIP limits, filtering, `board.card.move` |
| 3. Trees and bridges | Stage 2, desktop-integration shell drag and drop | Tree View reordering, swimlanes, Transfer List, the bridge to shell drag and drop, Docking and the Tab Strip moved onto the model |

The agents spec's Task Board (its Stage 2) is built on the Kanban Board and waits for Stage 2 here.

Tickets are written for Stage 1 only.

## User Stories

### Dragging and dropping

1. As a user, I want to drag an item and see where it will land before I let go, so that I drop it in the right place.
2. As a user, I want the list to scroll when I drag near its edge, so that I can move an item past the visible part.
3. As a user, I want to drag several selected items at once and see how many I carry, so that I move a group in one step.
4. As a user, I want Esc to cancel a drag and put everything back, so that a wrong drag costs nothing.
5. As a user, I want a drop target to show whether it accepts what I carry, and whether it moves, copies or links it, so that I know what will happen.
6. As an app developer, I want one drag-and-drop model with typed payloads and accept rules, so that my own Components work with the built-in ones.
7. As an app developer, I want to drag items between windows of my app, so that multi-window apps feel like one app.

### Reordering and moving

8. As a user, I want to reorder a list by dragging an item or its handle, so that I put things in my own order.
9. As a user, I want a move the app refuses to slide back with a reason, so that I understand why it did not work.
10. As an app developer, I want to confirm or refuse each move, synchronously or after a server call, so that the order on screen matches my data.
11. As an app developer, I want reordering to work without any handler when my collection is writable, so that simple lists need no code.
12. As a keyboard user, I want Alt+Up and Alt+Down to move the focused item, so that I reorder without a mouse.
13. As a screen reader user, I want to pick up an item, move it with the arrows, hear where it is and drop it, so that I can reorder as easily as anyone else.
14. As a user, I want to rebind the reorder shortcuts, so that they do not clash with my own.

### Item Grid

15. As a user, I want to browse thousands of files or photos as tiles, so that I recognize items by their look.
16. As a user, I want to make tiles bigger or smaller with a slider or Ctrl+wheel, so that I choose between overview and detail.
17. As a user, I want items grouped under headers that stay visible while I scroll, so that I always know which group I am in.
18. As a user, I want to select tiles by clicking, Ctrl-clicking, Shift-clicking and drawing a marquee, so that I select many tiles quickly.
19. As a keyboard user, I want arrow keys to move by row and column and typing to jump to an item, so that I navigate the grid without a mouse.

### Kanban Board (Stage 2)

20. As a user, I want to move cards between columns by dragging or with the keyboard, so that I update work as it progresses.
21. As a user, I want a column over its WIP limit marked, so that I see where work piles up.
22. As a user, I want to collapse columns, reorder them and add a card at the top or bottom of a column, so that the board fits how I work.
23. As an app developer, I want a board of thousands of cards to scroll and drag smoothly, so that large projects stay usable.

### Agents, contributors and performance

24. As an Agent author, I want to select and move items through Automation and Commands, so that my Agent can organize a collection.
25. As an app developer, I want an Agent's moves to go through the same Move Handler as a drag, so that one rule protects my data.
26. As a contributor, I want scripted drag sequences and a fake Move Handler, so that drag and drop is tested deterministically.
27. As an app developer, I want 100,000 tiles or items to scroll, drag and marquee-select at 0 bytes allocated per frame, so that collections never slow the app.

## Implementation Decisions

### Packages

- `Gooey.Components` holds the drag-and-drop model, Drop Target, Reorderable, the Move Handler, Item Grid, Sortable List and Kanban Board.

### Drag-and-drop model

- A **Drag Session** starts when a Draggable passes the drag threshold Token. It carries a **Drag Payload** with one or more typed formats, like the clipboard, and the allowed Effects (move, copy, link).
- **Drop Target** is a public Behavior, next to Draggable. It declares the formats it accepts and a rule that picks the Effect from the payload, the drop position and the modifier keys.
- While dragging, the target under the pointer shows an insertion indicator or a highlight; a preview follows the pointer in an Overlay (ADR-0022). Dragging several items shows a stack with a count badge.
- Near a scrollable edge the target auto-scrolls, faster the closer the pointer is; the speed and edge size are Tokens.
- Esc cancels the drag and restores everything.
- Payloads stay in-process and are never serialized inside one window.
- Each window has its own UI thread (ADR-0024), so a drop in another window receives the payload as data, never as Elements.
- The shell bridge (desktop-integration) maps payload formats to system formats in Stage 3.
- Docking and the Tab Strip move onto this model in Stage 3; until then they keep their own drags.

### Reorderable and the Move Handler

- **Reorderable** is a public Behavior for collections. List Box and Item Grid use it in Stage 1, Tree View in Stage 3.
- A move is shown at once: the item takes its new place on screen.
- Then the app's **Move Handler** receives the source collection, the items, the target collection and the index. It may answer synchronously or asynchronously.
  - Accepted: the app updates its Signal Collection and the move settles.
  - Refused or failed: the items animate back, and the reason appears in an Info Bar or a Toast.
- Without a Move Handler, a writable bound Signal Collection is changed directly; a read-only one refuses every move.
- Moves between two collections go through the target's Move Handler.

### Keyboard reordering

- Alt+Up and Alt+Down (Alt+Arrow in all four directions in grids) move the focused item.
- Grab mode: Space picks the item up, the arrows move it, Space drops it and Esc cancels.
- Each step is announced through a Live Region, for example "Moved to position 3 of 12".
- Both are Commands, so users can rebind them.

### Item Grid

- Built on the virtualized Wrap Panel (`docs/specs/layout-and-docking/spec.md`). Tiles have one uniform size per group.
- Groups have sticky headers.
- Zoom changes the tile size through a Token-backed value, from a slider or Ctrl+wheel.
- Selection: single, multiple and range, with Ctrl and Shift clicks, and marquee selection that auto-scrolls.
- Arrow keys move by row and column; Typeahead jumps to an item. Items use templates.
- Reordering is off by default and turned on with Reorderable.

### Sortable List

- A List Box preset with drag handles and Reorderable on. Virtualized as List Box is.

### Kanban Board (Stage 2)

- Columns come from a Signal Collection; each column is a virtualized list of cards, and the board is virtualized horizontally.
- Cards use templates. Columns can be reordered and collapsed, and have a quick add at the top or bottom.
- WIP limits warn: the column count turns to the error color and a Validator message explains it. The Move Handler can still refuse.
- Filtering by a predicate; there is no built-in filter bar.
- In grab mode, Left and Right move a card to the next column.
- Out of the first version: swimlanes (Stage 3), card aging and burndown (app level).

### Tree View reordering (Stage 3)

- A drop on the top quarter of a row goes before it, on the middle half into it, and on the bottom quarter after it.
- A collapsed node expands after the pointer stays over it for an expand delay Token (700 ms).
- Dropping a node into itself or one of its descendants is never allowed.

### Automation and Agents

- Collections expose the List, Grid and Selection patterns (ADR-0008).
- Moves are Commands, `collection.move` and `board.card.move`, with generated schemas (ADR-0010). They go through the same Move Handler as a drag.
- Their Command Risk is safe by default; an app can raise it for one collection or board.

### Glossary

- `CONTEXT.md` gains a Collections section with Drag Session, Drag Payload, Drop Target, Reorderable, Move Handler, Item Grid, Sortable List and Kanban Board.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: item order, selection, drawn pixels, announcements, Automation values and allocations.
- **Scripted drag sequences** of Input Events drive drags, auto-scroll, marquee selection and cancelling, as in the layout-and-docking spec.
- **A fake Move Handler** accepts, refuses, delays or throws, to test optimistic moves and rollback.
- **The Animation Clock is stepped by hand** for settling and rollback Animations.
- **The headless window in `Gooey.Testing`**, with Automation assertions and Live Region announcements read through Automation.
- **Golden images** (WARP) of the insertion indicator, the drag stack, the marquee, sticky headers and focus, at each Density, right-to-left, light, dark and high contrast.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - An Item Grid of 100,000 tiles: scrolling, and a marquee selection that auto-scrolls across 10,000 tiles.
  - A Sortable List of 100,000 items: dragging with auto-scroll from top to bottom.
  - Stage 2: a Kanban Board of 50 columns of 2,000 cards: dragging a card across the board.
- **No test-only hooks.**

## Out of Scope

- Masonry and Carousel: possible later additions to the Layout category.
- Card aging, burndown and other project-management features: app level.
- A built-in filter bar for the Kanban Board.
- Shell drag and drop before Stage 3: desktop-integration.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- The State Matrix Grid of `docs/specs/review-and-inspection/spec.md` is built on the Item Grid.
- Kanban Board moves and their rollbacks are recorded on the Undo Stack of `docs/specs/viewers-and-canvas/spec.md`.
- The Document Editor's block drag handles (`docs/specs/rich-text-editing/spec.md`) use the Reorderable Behavior, and images dropped into rich text arrive as a Drag Payload.
- The Status Board of `docs/specs/monitoring-and-live-status/spec.md` is built on the Item Grid.
- Scheduler and Gantt Chart drags (`docs/specs/planning-and-scheduling/spec.md`) use the Drag Session and the Move Handler.
