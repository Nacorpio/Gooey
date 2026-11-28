# Viewers and canvas: Pan and Zoom, the Image Viewer, the Infinite Canvas, diagrams, node graphs, PDF and the Undo Stack

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 13 of the Component categories in the components spec's Further Notes. It also defines the Undo Stack, which Gooey did not have and which the Settings Page, the Kanban Board and every editor need. It builds on the core framework spec (Image primitive, input, Signal Collections, Commands, Automation), the vector spec (`Path`), the collections-and-boards spec (Drag Payload, Drop Target, marquee selection), the review-and-inspection spec (Image Surface), ADR-0003 (struct-of-arrays) and ADR-0002 (no Skia).

## Problem Statement

Photo tools, whiteboards, diagram editors, visual programming tools, map-like dashboards and document apps all need a view that pans and zooms smoothly over content much larger than the window. Each needs more on top: sharp pixels for images, unbounded space with hundreds of thousands of items for whiteboards, connectors that route around shapes for diagrams, typed ports for node graphs, and text search for PDFs. Built separately, each would get its own camera, its own gestures and its own precision bugs far from the origin. Editing any of them needs undo, and Gooey has no undo model at all.

## Solution

Six Components in layers, plus a shared Undo Stack:

1. **Pan and Zoom**: the base viewport, with a camera transform, inertia, zoom to fit, zoom limits and an optional minimap.
2. **Image Viewer**: a preset on the Image Surface (Pan and Zoom with the Image primitive) with fit, 100%, rotation, EXIF orientation and a gallery strip.
3. **Infinite Canvas**: Pan and Zoom over unbounded world coordinates, with lightweight Canvas Items, a spatial index, level of detail and editing.
4. **Diagram Surface**: the Infinite Canvas with shapes, Connectors, routing and auto-layout.
5. **Node Graph Editor**: the Diagram Surface with typed Ports and Connection Rules.
6. **PDF Viewer**: paged content on Pan and Zoom, rendered by PDFium in an opt-in package.

- **Undo Stack**: undoable edits, Transactions, coalescing and the `edit.undo` and `edit.redo` Commands, shared by every editor.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Viewport and undo | components Waves 1 to 3, core M4 (input) | Pan and Zoom, the Image Surface moved onto it, Image Viewer, Undo Stack |
| 2. Infinite Canvas | Stage 1, vector Stage 1 (paths), collections-and-boards Stage 1 | Canvas Items in struct-of-arrays, the spatial index, level of detail, realized subtrees, editing (select, handles, snapping, nudge, z-order, grouping, align), clipboard and drop, Automation |
| 3. Diagram Surface | Stage 2 | Connectors, `IConnectorRouter`, `IGraphLayout` with layered and force layouts, the JSON document format |
| 4. Node Graph Editor | Stage 3 | Ports, Connection Rule, reroute nodes, comment frames, groups, minimap, state reported by the app |
| 5. PDF Viewer | Stage 1, in parallel with Stages 2 to 4 | `Gooey.Pdf`, PDFium behind `IPdfRenderer`, ADR-0026, tiles, thumbnails, outline, links, text selection, search, rotation |

Later: PDF form filling and annotations, and printing once a print spec exists. Agents Stage 4 (Workflow Graph) waits for Stage 4 here.

Tickets are written for Stage 1 only.

## User Stories

### Pan and Zoom

1. As a user, I want to pan with the wheel, a touchpad, touch, Space+drag or the middle button, so that I move around the way my device works best.
2. As a user, I want to zoom with Ctrl+wheel, pinch or the keyboard, always around the pointer, so that what I look at stays under my cursor.
3. As a user, I want panning and zooming to glide to a stop, so that navigation feels natural.
4. As a user, I want a minimap showing where I am, which I can drag, so that I never get lost in large content.
5. As an app developer, I want one viewport Component under every viewer, so that all of them navigate the same way.

### Image Viewer

6. As a user, I want to fit an image to the window, see it at 100% and rotate it, and see photos upright whatever their EXIF orientation, so that I view images properly.
7. As a user, I want a strip of thumbnails to move between images, so that I browse a folder quickly.
8. As a user, I want an option for the wheel to zoom instead of pan, so that the viewer works like the photo apps I know.

### Infinite Canvas

9. As a user, I want a canvas that never ends and stays sharp and steady at any zoom, far from the start, so that I can work on large boards.
10. As a user, I want to select, move, resize and rotate items with handles, with snapping to a grid and to other items, so that I arrange things neatly.
11. As a user, I want to group, align, distribute and reorder items and nudge them with the arrow keys, so that I lay out precisely.
12. As a user, I want to paste and drop content onto the canvas, so that I bring things in from anywhere.
13. As an app developer, I want 100,000 items on a canvas to pan and zoom smoothly, so that big boards stay usable.

### Diagrams and node graphs

14. As a user, I want connectors that stay attached and route around shapes, with labels and arrowheads, so that diagrams stay readable as I edit.
15. As a user, I want to lay out a diagram automatically, with the change animated, so that a messy diagram becomes clear in one step.
16. As a user, I want to link node ports and see at once which ports accept the link, so that I build valid graphs.
17. As a user, I want reroute nodes, comment frames, groups and a minimap, so that large graphs stay organized.
18. As an app developer, I want to show errors, running nodes and value previews from my own evaluation, so that the graph shows what my program does.
19. As an app developer, I want to save and load diagrams and node graphs in a documented JSON format, so that simple apps need no model of their own.

### PDF Viewer

20. As a user, I want to read a PDF page by page or continuously, fit to width or page, and rotate it, so that I read comfortably.
21. As a user, I want thumbnails, the outline and working links, so that I move through long documents.
22. As a user, I want to select and copy text and search with every match highlighted, so that I use the document's content.
23. As a user, I want a hostile PDF to fail safely, so that opening a file never harms me.

### Undo

24. As a user, I want to undo and redo every edit, with related edits undone together, so that mistakes cost nothing.
25. As an app developer, I want one Undo Stack per document, shared by every editor in it, so that undo works across my app's views.
26. As a user, I want edits made by an Agent marked in the undo history, so that I can undo what an Agent did.

### Accessibility, contributors and performance

27. As a screen reader user, I want canvas items, connections and PDF text read to me, and to move between items with Tab, so that I can use canvases and documents.
28. As a contributor, I want fakes for the PDF renderer, the router and the layout, and scripted gestures, so that every viewer is tested deterministically.
29. As an app developer, I want a 1,000-page PDF to show its first page in under 200 ms and scroll smoothly, so that documents open instantly.

## Implementation Decisions

### Packages

- `Gooey.Components` holds Pan and Zoom, the Image Surface, the Image Viewer and the Undo Stack.
- **`Gooey.Canvas`** (new) holds the Infinite Canvas, the Diagram Surface and the Node Graph Editor.
- **`Gooey.Pdf`** (new, opt-in) holds the PDF Viewer and ships PDFium. ADR-0021 gets a note for both packages.

### Pan and Zoom

- A camera transform with `double` world coordinates. The GPU receives `float` positions relative to the camera, rebased every frame, so content never jitters far from the origin. Hit testing runs in `double`.
- Zoom limits are a Token, 1% to 10,000% by default. Zoom always centers on the pointer.
- Input:
  - The wheel pans; Ctrl+wheel zooms.
  - On a precision touchpad, two fingers pan and a pinch zooms.
  - Touch pans and pinch-zooms with inertia.
  - Space+drag and middle-drag pan.
  - The pen draws or selects, as the app decides.
- Zoom in, zoom out, fit (`0`) and 100% (`1`) are Commands bound to `+`, `-`, `0` and `1`; zoom changes animate with a Motion Token.
- An optional minimap shows the content and the viewport rectangle, which the user can drag.

### Image Surface and Image Viewer

- The Image Surface (`docs/specs/review-and-inspection/spec.md`) becomes Pan and Zoom with the Image primitive, nearest-neighbour sampling above 100% and a pixel grid; its public API is unchanged.
- The Image Viewer is a preset on it: fit, 100%, rotate, EXIF orientation, a gallery strip, and a setting that makes the wheel zoom.

### Infinite Canvas (Stage 2)

- Content is **Canvas Items**: lightweight items stored in struct-of-arrays (ADR-0003) and drawn directly as paths, text and images, not Elements.
- A **spatial index** finds what is visible and what is under the pointer: a uniform tile grid with an R-tree fallback for very uneven content.
- **Level of detail**: far out, items draw as simplified shapes or boxes, and text below a minimum pixel size draws as bars.
- An item gets a full Element subtree (for example an embedded Text Box) only while it is visible and close enough to read, like virtualization; subtrees are recycled.
- Editing: selection by click, Shift-click and marquee; handles to move, resize (Shift keeps proportions) and rotate; snapping to the grid and to smart guides on other items' edges and centers, with the distance as a Token and Alt turning it off; z-order, grouping, align and distribute; arrow-key nudging, ten times further with Shift.
- Every change goes through the Undo Stack.
- Copy, paste and drop use the Drag Payload formats and the Drop Target of `docs/specs/collections-and-boards/spec.md`.

### Diagram Surface (Stage 3)

- Built-in shapes: rectangle, ellipse, diamond, text, image and group. Shape libraries belong to apps.
- **Connectors** attach to anchor points on shapes and follow them when they move. Routing is straight, orthogonal with obstacle avoidance or Bézier, behind a public `IConnectorRouter` Strategy. Connectors carry labels and arrowheads.
- **Auto-layout** goes through a public `IGraphLayout` Strategy, with a layered (Sugiyama) and a force-directed layout built in; a layout change animates.

### Node Graph Editor (Stage 4)

- Nodes have typed input and output **Ports**.
- A public **Connection Rule** decides whether two Ports can link: type compatibility, how many links a Port takes, and whether cycles are allowed. While a link is dragged, incompatible Ports dim.
- Reroute nodes, comment frames, collapsible groups and a minimap.
- Evaluation belongs to the app. The editor draws the state the app reports: errors, a node running, and value previews on links.

### Data ownership

- The app owns the content: items, connectors and nodes bind to its Signal Collections, and every edit flows back through Commands and the Undo Stack.
- An optional JSON document format with a published schema saves and loads diagrams and node graphs for apps without their own model.
- Editing by several people at once: `docs/specs/collaboration/spec.md`.

### PDF Viewer (Stage 5)

- PDFium, the BSD-licensed engine from Chrome, behind a public `IPdfRenderer` Strategy, in `Gooey.Pdf`. ADR-0026 records the native dependency, as ADR-0002 did for Skia.
- PDFs are untrusted: JavaScript and XFA are off; page count, page size and render time are limited; the PDFium build is fuzzed.
- Pages render as tiles on a worker thread and are cached as GPU textures by page, zoom bucket and tile.
- First version: continuous and single-page modes; fit width, fit page or a set zoom; page thumbnails, the outline and links; text selection and copy; search with every match highlighted; rotation.
- Later: form filling, annotations and printing.

### Undo Stack

- `UndoStack` is a public type. An undoable edit is a record with Do and Undo.
- A **Transaction** groups several edits into one undo step; edits that follow quickly (typing, nudging) coalesce within a window Token.
- `edit.undo` and `edit.redo` are Commands. A new edit clears the redo history.
- There is one stack per document, scoped through the Environment, so every view of that document shares it.
- Edits made by an Agent are recorded on the same stack, with the Agent Badge on their entries.
- The Settings Page (`docs/specs/settings-and-preferences/spec.md`) and the Kanban Board (`docs/specs/collections-and-boards/spec.md`) adopt it when they are built.

### Accessibility and Automation

- Canvas Items are Automation nodes with their own roles and names; items far off screen are listed but not realized.
- Tab moves between items in reading order (top-left to bottom-right) or an order the app sets; arrows nudge the selection; Enter edits an item; Esc leaves the canvas.
- Diagrams and node graphs announce connections, for example "Output Result connects to Input A of Add".
- PDF text is exposed through the Text pattern, page by page.
- Canvas edits are Commands with generated schemas (ADR-0010), so Agents edit through the same path as users.

### Glossary

- `CONTEXT.md` gains a Viewers and canvas section with Pan and Zoom, Image Viewer, Infinite Canvas, Canvas Item, Diagram Surface, Connector, Node Graph Editor, Port, Connection Rule, PDF Viewer, Undo Stack and Transaction.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the camera, drawn pixels, item positions, selection, the undo history, Automation values and allocations.
- **Scripted Input Events**, including precision touchpad gestures, touch pinches and pen input.
- **The Animation Clock is stepped by hand** for inertia and animated zoom.
- **Fakes through public Strategies**: `IPdfRenderer`, `IConnectorRouter` and `IGraphLayout`.
- **A PDF fixture set**, including malformed and hostile files, checks the limits.
- **Undo Stack tests** through its public API: Transactions, coalescing, and the redo history cleared by a new edit.
- **The headless window in `Gooey.Testing`**, with Automation assertions and golden images (WARP) of handles, guides, connectors, the pixel grid and the minimap, at each Density, light, dark, high contrast and right-to-left.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - Stage 1: panning and pinch-zooming a 4K image, with inertia.
  - Stage 2: an Infinite Canvas of 100,000 items, panning and zooming out until all are visible; a marquee selection of 10,000 items.
  - Stage 4: a graph of 2,000 nodes and 4,000 links, dragging a node while its links reroute.
  - Stage 5: scrolling a 1,000-page PDF, with the first page in under 200 ms and tiles rendered off the UI thread.
- **No test-only hooks.**

## Out of Scope

- Multi-user editing: `docs/specs/collaboration/spec.md`, which also anchors comments to Canvas Points and shows Live Cursors in world coordinates.
- PDF form filling, annotations and printing in the first version.
- Shape libraries and graph evaluation: apps.
- A PDF engine of our own.

## Further Notes

- Stage 1 is ticketed under `issues/`; later stages are ticketed when they become next.
- ADR-0026 (PDFium) is written with Stage 5.
- The agents spec's Workflow Graph builds on the Node Graph Editor, and its Message Flow can use the Diagram Surface.
- Rich text Steps (`docs/specs/rich-text-editing/spec.md`) are grouped into Undo Stack Transactions; an Agent's Steps form one entry labeled with the Agent's name.
- PDF Viewer search hits draw with Highlighted Text from precomputed ranges (`docs/specs/text-display-helpers/spec.md`).
- The Time Axis of `docs/specs/planning-and-scheduling/spec.md` pans and zooms horizontally on Pan and Zoom.
- The Infinite Canvas and the Diagram Surface snap through the Snap Service, and canvases can show the Rulers and Guides and the Tool Palette of `docs/specs/creative-and-pro-tool-controls/spec.md`.
