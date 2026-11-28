# Data views: Data Grid, Table and Tree Grid

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is the second Component category spec listed in the components spec's Further Notes. It builds on the core framework spec (virtualized layout, Signal Collections, Commands, Automation, the generators), the components spec (Waves 1 to 3), the Chat List spec (variable-height rows in a Fenwick tree) and the identity-and-reactions spec (Avatar cells).

## Problem Statement

Business apps, tools and dashboards are built around grids: orders, logs, tickets, prices, files. Gooey's design principle is to show more information at once, and no Component shows more than a grid. Gooey has none. The common grids in other frameworks are where they are weakest: WPF's DataGrid virtualizes columns poorly and slows down with many columns, reflection-based column binding breaks under NativeAOT and boxes every value, live-updating cells redraw whole rows, and keyboard, copy and screen reader support are often incomplete. An app developer who needs a million rows, two hundred columns or a trading screen has to buy a third-party grid or build one.

## Solution

One **Data Grid** engine in `Gooey.Components`, with two presets: **Table**, a lightweight read-only grid for small and medium data, and **Tree Grid**, which shows hierarchical rows. The engine virtualizes rows and columns, so a frame costs the visible cells and not the size of the data. Rows are the app's records in a Signal Collection; columns are typed definitions with accessors that read values without reflection or allocation, written by hand or generated from attributes. Sorting, filtering, grouping, aggregation, data loading and export are replaceable Strategies, every action is a Command, and the Scenarios check a million rows by two hundred columns at 0 bytes per frame.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Read-only grid | core M3 (layout), M4 (input), M7 (Automation), components Wave 1 | The engine, virtualization on both axes, typed columns and the generator, cell templates, column sizing, reordering and pinning, sorting and the data source, selection, keyboard and copy, Table, Automation, Scenarios |
| 2. Editing, filtering and grouping | Stage 1, components Waves 2 and 3, the Forms and flows category spec | Inline editing with validation and undo, paste, filter menus, the filter row, quick search, filter chips, grouping, aggregates, the column chooser in a Popover |
| 3. Tree Grid, live data and export | Stage 2 | The Tree Grid, live cell updates with change flashes, CSV and TSV export and the export Strategy |

Tickets are written for Stage 1 only.

## User Stories

### Showing data

1. As an app developer, I want to bind a Data Grid to a Signal Collection of my records, so that the grid shows my data and follows its changes.
2. As an app developer, I want typed column definitions that read values without reflection, so that my grid works under NativeAOT and allocates nothing per frame.
3. As an app developer, I want columns generated from attributes on my record type, so that a simple grid needs almost no code.
4. As an app developer, I want to load, sort and filter data on my server through a data source, so that the grid works on data too large to hold in memory.
5. As a user, I want to scroll smoothly through a million rows and two hundred columns, so that the size of the data never slows me down.
6. As a user, I want to freeze columns on either side and the header rows at the top, so that I keep my bearings while scrolling.
7. As a user, I want numbers aligned on the decimal point, dates in my format, check boxes for yes or no values, images, progress bars and Avatars in cells, so that each value is easy to read.
8. As an app developer, I want to put any Component in a cell through a Slot, so that I can show custom content.
9. As an app developer, I want a Table for small read-only data with a dense, clean look, so that I do not configure a full grid for a simple list.
10. As a user on a large screen, I want compact Density to show sixty or more rows at once, so that I see more of my data.

### Columns and sorting

11. As a user, I want to resize columns by dragging and auto-fit them by double-clicking the header edge, so that every value fits.
12. As a user, I want to reorder, hide, show and pin columns, so that the grid shows what I need where I want it.
13. As a user, I want my column layout remembered, so that I arrange it once.
14. As a user, I want to sort by clicking a header and by several columns with Shift+click, with indicators that show the order, so that I find what I need.
15. As a user, I want sorting to follow my language's rules, so that names sort the way I expect.
16. As a user, I want sorting a million rows to finish quickly without freezing the window, so that the app stays responsive.

### Selection, keyboard and copy

17. As a user, I want to select cells, rows or ranges, including several ranges with Ctrl, so that I can work with any part of the data.
18. As a keyboard user, I want spreadsheet keys (arrows, Home and End, Ctrl+arrow to the edge of the data, Page Up and Page Down, Shift to extend), so that I move as fast as in Excel.
19. As a user, I want to copy a selection and paste it into Excel with its columns intact, or into a chat as Markdown, so that data moves easily between apps.

### Editing, filtering and grouping

20. As a user, I want to edit a cell by pressing F2 or Enter, double-clicking or typing, with an editor that fits the type, so that I correct data in place.
21. As a user, I want Esc to cancel an edit, Tab to move to the next cell, Enter to commit and move down, and undo to work, so that editing feels like a spreadsheet.
22. As a user, I want invalid values rejected with a clear message, so that I do not save bad data.
23. As a user, I want to paste a block of values into editable cells, so that I can fill many cells at once.
24. As a user, I want to filter each column with a menu that fits its type, an optional filter row and a quick search across all columns, with active filters shown as chips, so that I narrow the data and see what is applied.
25. As a user, I want to group rows by one or more columns, with collapsible groups, counts and totals, so that I see the shape of the data.

### Hierarchies, live data and export

26. As a user, I want to see hierarchical data, such as folders or an organization, as rows I can expand and collapse, so that I explore it in a grid.
27. As a trading or monitoring app user, I want changed values to update instantly and flash briefly, so that I notice what changed.
28. As a user, I want rows not to jump while I have a cell focused or am editing, even when live data would re-sort them, so that I do not lose my place.
29. As a user, I want to export the grid to CSV, and as an app developer to add formats such as XLSX, so that data can leave the app.

### Accessibility and Agents

30. As a screen reader user, I want each cell read with its column header and position, so that I understand where I am.
31. As an Agent author, I want to sort, filter, group, go to a cell and export through Commands, so that my Agent works with the grid the way a user does.
32. As an Agent author, I want the Automation Snapshot to show the visible cells and the total counts, so that I can read a huge grid without loading all of it.

### Contributors

33. As a contributor, I want a seeded generator of a million rows by two hundred columns with mixed types, so that tests and Scenarios use realistic, repeatable data.
34. As a contributor, I want a fake data source that simulates slow pages, errors and remote sorting, so that loading is tested without a server.

## Implementation Decisions

### One engine, two presets

- The **Data Grid** is the engine. **Table** is a preset: read-only, with no column moving or pinning, the `table` role and a denser default look. **Tree Grid** is a Data Grid whose rows are hierarchical; it flattens its expanded nodes into one virtualized list, as Tree View does.
- All three share virtualization, columns, selection, keyboard handling and Automation.
- They live in `Gooey.Components`; NativeAOT trimming removes them from apps that do not use them. The column accessor generator lives in `Gooey.Generators`.

### Data and columns

- Rows are the app's records in a Signal Collection (ADR-0017); the grid never copies them into its own model.
- A column is a typed definition: a header, a value accessor, a cell template, a width and its options. Accessors are `static` lambdas or generated code, never reflection, so reading a value neither boxes nor allocates.
- The generator emits column definitions from attributes on the app's record type. The engine never depends on the generator; hand-written columns are equal citizens.
- An `IDataGridSource` Strategy supplies rows. The in-memory source sorts, filters and groups off the UI thread; a remote source does them on the app's server and pages the results.

### Virtualization

- Rows and columns are both virtualized; a frame costs the visible cells.
- Fixed row height is the fast path. Variable row heights use a Fenwick tree of heights, as in the Chat List.
- Columns can be frozen at either side and header rows at the top, each drawn as a separate pane that scrolls along one axis only.
- Cells are Elements in the struct-of-arrays Element store (ADR-0003), recycled by cell template as they scroll.

### Cells

- Built-in cell templates by type: text, number, date, Boolean (Checkbox), image, progress, and Avatar (`docs/specs/identity-and-reactions/spec.md`). A custom Slot holds any Component.
- Numbers align on the decimal point by default. Dates and numbers format with the user's culture.

### Columns

- Resize by dragging a header edge; double-click it to auto-fit to a sample of the visible rows.
- Reorder by dragging a header. Hide and show through a column chooser, which works through Automation and Commands in Stage 1 and in a Popover once components Wave 3 exists. Pin to either side.
- The column layout (order, widths, hidden and pinned columns, sort) is stored per user through the settings store that Density uses.

### Sorting

- Click a header to sort; Shift+click adds a column to a multi-column sort. Indicators show direction and order.
- Comparers are culture-aware by default and replaceable Strategies per column.
- The in-memory source sorts an array of row indices on a worker thread and swaps it in with one Signal write, so the app's records never move and the UI thread does constant work at commit.

### Selection, keyboard and copy

- Selection modes: cell, row and range, with several ranges through Ctrl.
- Spreadsheet keys: arrows, Home and End, Ctrl+arrow to the edge of the data, Page Up and Page Down, Shift to extend, Ctrl+A to select all.
- Copy writes TSV and HTML, so Excel keeps the columns, and Markdown as an extra format.

### Editing (Stage 2)

- F2, Enter, a double-click or typing starts an edit. Each type has an editor: Text Box, Number Box, Select, Checkbox, and the date and time pickers from Stage 2 of the Date and time spec (`docs/specs/date-and-time/spec.md`), whose Relative Time also serves as a cell template.
- Esc cancels, Tab moves to the next cell, Enter commits and moves down. Validation uses the Validators and display policy of the Forms and flows spec (`docs/specs/forms-and-flows/spec.md`).
- Each commit runs a Command, so undo works. Pasting a block of values fills editable cells.

### Filtering and grouping (Stage 2)

- A filter menu on each header, by column type: text (contains, equals, starts with), number range, date range, and a value list for Booleans and enumerations. An optional filter row under the headers, a quick search across all columns, and chips above the grid for active filters.
- Grouping by one or more columns through a grouping area or a header menu. Group header rows collapse and show counts and aggregates (sum, average, minimum, maximum, count). A footer row shows aggregates for the whole grid. Filters and Aggregators are replaceable Strategies.

### Live data (Stage 3)

- Each visible cell is bound to its value's Signal, so a change redraws only that cell.
- An optional flash on change (a Token) highlights it; with reduced motion it is a static marker instead.
- Re-sorting caused by live changes waits while the user has a cell focused or is editing.

### Export (Stage 3)

- CSV and TSV export is built in. Other formats, such as XLSX, come through a public export Strategy; Gooey ships no spreadsheet library.

### Automation and Commands

- Roles: `grid` for the Data Grid, `treegrid` for the Tree Grid, `table` for the Table, with row and column counts, and each cell announced with its column header and position (ADR-0008).
- The Automation Snapshot covers the visible cells and reports the totals.
- Commands (ADR-0010): `grid.sort`, `grid.filter`, `grid.group`, `grid.goTo(row, column)`, `grid.export` and the edit Commands.

### Glossary

- `CONTEXT.md` gains a Data views section with Data Grid, Table, Tree Grid, Data Grid Source and Aggregator.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: which cells are drawn and where, values and their formatting, selection, focus, the clipboard, Automation and allocations. It never reaches into the index arrays or the recycling pool.
- **The headless window in `Gooey.Testing`** with the recording backend asserts which cells are drawn at which positions.
- **A seeded synthetic row generator** produces up to 1,000,000 rows by 200 columns of mixed types, long text, empty values, right-to-left text and very large numbers.
- **A fake `IDataGridSource`**, supplied through its public Strategy, simulates slow pages, errors and remote sorting.
- **Clipboard tests** go through the public platform clipboard service and check TSV, HTML and Markdown.
- **Golden images** (WARP) of headers, sort indicators, frozen dividers, selection, focus, each cell type, each Density, light, dark and high contrast, and right-to-left.
- **Generator snapshot tests** check the emitted column definitions.
- **Automation Tree assertions** for roles, counts, header announcements and the windowed snapshot.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame:
  - scrolling 1,000,000 rows by 200 columns vertically and horizontally;
  - sorting 1,000,000 in-memory rows within 300 ms while the window stays responsive;
  - a dense layout at compact Density with 60 or more visible rows;
  - in Stage 3: 10,000 cell changes per second with flashes on, and a Tree Grid with 100,000 expanded nodes.
- **No test-only hooks.**

## Out of Scope

- Formulas and a spreadsheet engine.
- Pivot tables.
- Charts inside the grid beyond progress cells: the Charts category spec.
- Printing.
- Built-in XLSX, ODS or other office formats: through the export Strategy.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- The Property Grid in the developer-tools spec is a different Component: it shows one object's properties, not rows of records.
- The settings store is `ISettingsStore` from the settings-and-preferences spec (`docs/specs/settings-and-preferences/spec.md`), with its scopes, policy locks and migration.
- The Gantt Chart of `docs/specs/planning-and-scheduling/spec.md` shows its tasks in a Tree Grid beside bars on the Time Axis.
