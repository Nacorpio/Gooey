# Components: the built-in Components, in three waves

Status: ready-for-agent

Grilled with the author on 2026-11-28 in three rounds; every recommendation was accepted. This spec builds on the core framework spec (`docs/specs/core-framework/spec.md`) and does not repeat what the ADRs decide.

## Problem Statement

The core framework delivers primitives only: Box, Text, Image and a virtualized list. An app developer who wants a button, a text field, a menu or a command palette has nothing to use, and five feature tickets in four specs (density 05, developer-tools 01 and 03, markdown 08, system-one 07) are blocked on built-in Components that nobody has defined. Nobody can tell which Components come first, what a finished Component must include, what the default look is, or how Components expose their behavior to Agents, Themes and Extensions.

## Solution

A `Gooey.Components` package of built-in Components, built in three waves that each start when the core milestones they need are done. Every Component meets one checklist (states, keyboard, Automation, right-to-left, Density, golden images, a Scenario at dense scale), uses only public APIs, and is assembled from public Behaviors that apps can reuse on any Element. The built-in Gooey Theme gives every Component a neutral, dense look that Themes can replace as data. Large Components (Chat List, Data Grid, Date Picker, Color Picker) get their own specs on top of this one.

## Waves

| Wave | Starts after | Components | Unblocks |
| --- | --- | --- | --- |
| 1. Basics | core M5 (Styling) | Button, Icon Button, Toggle Button, Checkbox, Radio Group, Switch, Label, Icon, Link, Separator, Stack, Scroll View, Card, Progress Bar, Progress Ring, Spinner, Badge | density 05 (Radio Group), markdown 08 (Icon Button for the copy button) |
| 2. Input and collections | core Text editing | Text Box, Number Box, Slider, Tabs, Splitter, Expander, List Box, Tree View | none on its own |
| 3. Overlays | core M8 (Overlays) | Tooltip, Menu, Context Menu, Menu Bar, Popover, Dialog, Select, Combo Box, Toast, Command Palette | system-one 07 (Command Palette), developer-tools 01 (Select for enum editors), element-reviewer Stage 3 |

Wave 1 starts before core M6 (Animation) and M7 (Automation). Its Visuals declare their Transitions as data and its Behaviors declare their Automation role, name and state as data from the start; the Transitions take effect when M6 lands, and one ticket in M7 adds Automation tests for every Component built so far. Golden images do not change when Transitions start working.

Tickets are written for the next wave only, as in the core spec.

## User Stories

### Using built-in Components

1. As an app developer, I want a set of built-in Components (buttons, toggles, text fields, lists, menus, dialogs), so that I can build an app without writing basic controls myself.
2. As an app developer, I want built-in Components in their own package, so that an app that draws everything itself, such as a game HUD, does not ship them.
3. As an app developer, I want every built-in Component to take a props record, so that I create it the same way as my own function Components.
4. As an app developer, I want a Button's `OnInvoke` to take a Command, so that the Button, its Key Binding, the Command Palette and Agents all run the same action.
5. As an app developer, I want to pass a lambda for actions that only change the UI, such as opening an Expander, so that I do not declare a Command for every toggle.
6. As an app developer, I want an analyzer warning when a lambda does more than write a Signal local to the Component, so that app actions do not become invisible to Agents by accident.
7. As an app developer, I want to choose a Style Variant with a type-checked name such as `ButtonVariants.Danger`, so that the IDE lists the Variants and typos fail to compile.
8. As a Theme author, I want to add my own Style Variants to built-in Components, so that my Theme can offer looks the Component's author did not foresee.
9. As an app developer, I want Stack to lay out children with a gap taken from spacing Tokens, so that my layouts follow the user's Density.
10. As an app developer, I want a Label that names another Element, so that screen readers announce the field's name and clicking the Label focuses the field.
11. As an app developer, I want an Icon Component that takes an icon name, so that I use a consistent icon set without managing image files.
12. As an app developer, I want any Element in an Icon's Slot, so that I can use my own image or vector icon instead.

### Quality and states

13. As an app user, I want every Component to show hover, pressed, focus, disabled and inactive-window states, so that I always know what will react to my input.
14. As a keyboard user, I want every Component to work without a mouse, so that I can use the whole app from the keyboard.
15. As a keyboard user, I want arrow keys to move within groups such as Radio Groups, Tabs, Menus and lists, and Tab to move between groups, so that navigation matches other desktop apps.
16. As a keyboard user, I want a visible focus ring when I navigate with the keyboard, so that I can see where I am.
17. As a mouse user, I want no focus ring after a click, so that the UI stays clean while I use the pointer.
18. As a screen reader user, I want every Component announced with its role, name and state, so that I hear the same UI that sighted users see.
19. As an Arabic or Hebrew user, I want Components to mirror for right-to-left text, so that the layout reads in my direction.
20. As an app user, I want Components to follow my chosen Density, so that I see more or less information at once without changing text size.
21. As an app user, I want hit targets never to shrink below the accessibility minimum at any Density, so that compact layouts stay usable.
22. As an app user, I want state changes to animate smoothly, so that the UI feels responsive and polished.
23. As an app user with reduced motion turned on, I want those Animations shortened or skipped, so that the app respects my setting.
24. As a pen or touch user, I want Components where pen and touch make sense (Slider, Splitter, Scroll View, lists) to respond to them, so that I can use the app on a tablet.

### Look

25. As an app developer, I want a built-in Gooey Theme that looks clean and dense, so that my app looks finished without a designer.
26. As an app user, I want light, dark and high-contrast Theme Variants, so that the app matches my system setting and my eyesight.
27. As a designer, I want a documented Token set (color roles, spacing scale per Density, radii, type ramp, elevation, Motion Tokens), so that I can make a full Theme by setting Tokens only.
28. As a designer, I want to choose another icon set through a Token, so that my Theme can change the icons without code.
29. As an app developer, I want to load an operating-system-like Theme later as data, so that my app can look native without Gooey shipping three designs.

### Behaviors

30. As a Component author, I want the Behaviors of built-in Components (Pressable, Focusable, Hoverable, Toggleable, Selectable, Draggable, Typeahead, Roving Focus) as public types, so that my Components behave exactly like the built-in ones.
31. As an app developer, I want to attach Pressable to any Element, so that a custom card gets keyboard activation, pointer handling and an Automation role without rewriting them.
32. As an app developer, I want to replace or add Behaviors on a built-in Component, so that I can change how it reacts without subclassing.

### Text input

33. As an app user, I want single-line and multi-line Text Boxes with placeholder text, so that I know what to type.
34. As an app user, I want a password mode that masks text and disables copying, so that my password is not exposed.
35. As an app user, I want undo and redo in Text Boxes, so that I can recover from editing mistakes.
36. As an app developer, I want maximum length and read-only settings, so that I can restrict input without custom code.
37. As an app user, I want a Number Box that accepts only numbers and steps with arrow keys, so that I enter numbers quickly and correctly.
38. As an app user, I want a Slider that I can drag, click or move with the keyboard, so that I pick a value however I like.

### Collections

39. As an app developer, I want List Box and Tree View bound to a Signal Collection, so that adding or removing an item updates only that item.
40. As an app developer, I want List Box and Tree View virtualized by default, so that 100,000 items scroll at 0 bytes allocated per frame.
41. As an app user, I want single and multiple selection with the keyboard and the pointer, including Shift and Ctrl ranges, so that lists work as in other desktop apps.
42. As an app user, I want to type the start of an item's name to jump to it, so that I find items in long lists quickly.
43. As an app user, I want to expand and collapse Tree View nodes with the arrow keys, so that I browse trees without a mouse.

### Overlays

44. As an app user, I want Menus, Context Menus and a Menu Bar with keyboard navigation and Key Bindings shown, so that I learn shortcuts while I use the menus.
45. As an app user, I want Tooltips after a short hover or on keyboard focus, so that I learn what an icon does.
46. As an app user, I want Select and Combo Box dropdowns that never get cut off by a small window, so that I can always see every option.
47. As an app developer, I want `Dialog.ShowAsync` to return the dialog's result, so that I write a confirmation flow in a few lines.
48. As an app user, I want a modal Dialog to keep focus inside it and close on Esc, so that I do not act on the content behind it by mistake.
49. As an Agent author, I want a modal Dialog to show as modal in the Automation Tree, so that my Agent knows it must answer the Dialog first.
50. As an app developer, I want to show a Toast through a service in the Environment, so that any Component can report a short message.
51. As an app user, I want a Toast to pause its timeout while I hover over it or focus it, so that it does not disappear while I read it.
52. As a screen reader user, I want Toasts announced politely, so that they do not interrupt what I am hearing.
53. As an app developer, I want to replace the Toast service, so that my app can show messages its own way.

### Command Palette

54. As an app user, I want to open a Command Palette with Ctrl+Shift+P and find any Command by typing part of its name or description, so that I can run anything without knowing where it lives.
55. As an app user, I want recently used Commands listed first, so that I repeat common actions quickly.
56. As an app user, I want each Command's Key Binding shown in the palette, so that I learn the shortcut.
57. As an app user, I want the palette to ask before a risky Command runs, as decided by its Command Risk, so that I do not destroy data by mistake.
58. As an app developer, I want to replace or wrap the palette's ranking through a public provider interface, so that I can add my own search, such as System One's natural-language routing.

### Localization

59. As an app developer, I want the text built into Components ("No results", "OK", "Cancel", icon button names) to come from a replaceable strings value in the Environment, so that my app can be translated.
60. As an app developer, I want to supply those strings from `.resx` resources, so that translation works under NativeAOT.

### Performance

61. As an app developer, I want every built-in Component to have a Scenario with a Performance Budget at dense scale, so that I know it stays fast in large screens.
62. As an app developer, I want hovering a Button to redraw only that Button, so that pointer movement over a dense screen costs almost nothing.
63. As an app developer, I want built-in Components to allocate nothing per frame once mounted, so that they never cause garbage collection pauses.

### Contributors and tools

64. As a contributor, I want one done-checklist for every built-in Component, so that I know when a Component is finished.
65. As a contributor, I want one test definition per Component to generate its whole golden-image grid, so that adding a state or Variant does not mean writing many tests.
66. As a contributor, I want golden images compared with a small tolerance on WARP, so that text antialiasing does not cause false failures.
67. As a reviewer, I want every built-in Component reviewed in the Element Reviewer once it exists, including the first wave, so that the whole set meets one quality bar.
68. As a feature spec author, I want each wave to name the feature tickets it unblocks, so that I know when my feature can start.

## Implementation Decisions

### Package

- Built-in Components live in a new `Gooey.Components` package that depends on `Gooey` and has no `InternalsVisibleTo`. The compiler then enforces ADR-0004's rule that built-in Components use only public APIs. ADR-0021 gets a note that adds this package; it holds many types, so it meets that ADR's rule against packages for one or two types.

### Done-checklist for every built-in Component

1. Behaviors and a Visual, separate (ADR-0004).
2. Documented Parts, Style Variants and Slots.
3. Every state: hover, pressed, focus, focus-visible, disabled, inactive window.
4. Keyboard navigation.
5. Automation role, name, state and the Commands it offers.
6. Right-to-left layout.
7. Spacing from Tokens, so Density applies; hit targets never below the accessibility minimum.
8. Golden images for every state, Style Variant, Theme Variant and Density, in left-to-right and right-to-left.
9. A Scenario with a Performance Budget at dense scale (ADR-0012).
10. XML documentation, and a section in the `docs/humans/` guides.

Pen, touch and drag apply where they fit the Component, not to every Component.

### Wave 1 data declared ahead of its systems

- Wave 1 Visuals declare Transitions and Behaviors declare Automation semantics as data before core M6 and M7 exist (ADR-0005, ADR-0009). An M7 ticket adds Automation tests for every Component built by then.

### Element Reviewer

- Wave 1 is gated by golden images and a manual look. When the Element Reviewer exists (`docs/specs/element-reviewer/spec.md`), it reviews every built-in Component, the first wave included: with quick approvals from its Stage 1, and with the wizard from its Stage 2. The Element Reviewer is built from these Components, so the first wave cannot wait for it.

### Actions

- `OnInvoke` and similar actions take a Command by default (ADR-0010).
- A lambda is allowed for actions that only change the UI. An analyzer in `Gooey.Generators` warns when such a lambda does more than write a Signal local to the Component.

### Style Variants

- A string-backed `StyleVariant` struct names a Variant. Each Component exposes its well-known Variants as static members (for example `ButtonVariants.Danger`). Themes and Extensions can define more, as ADR-0014 requires. The styling guide's string example is updated to the struct.

### Behaviors

- Behaviors are public types in `Gooey.Components`: Pressable, Focusable, Hoverable, Toggleable, Selectable (single and multiple), Draggable, Typeahead and Roving Focus, with more added as Components need them. Every built-in Component is assembled from them, and any Element can use them.
- Focus has two states for Styles: `focus` and `focus-visible`. The focus ring shows on `focus-visible` only, which is set by keyboard navigation, like CSS `:focus-visible`. Agents and screen readers see focus in both cases.

### Primitives over the core

- Stack is a flex Box whose direction and gap take spacing Tokens, so Density applies. If it turns out to add nothing over Box, it is dropped.
- Label is Text that names another Element: it sets that Element's Automation name, and clicking it focuses the Element.

### Gooey Theme and Tokens

- One built-in Gooey Theme, the same on every operating system: neutral and dense, in the spirit of Linear, Radix and shadcn. Muted surfaces, one accent color, thin borders, small radii, strong focus rings.
- Theme Variants: light, dark and high contrast.
- The spec's Token set: color roles, a spacing scale per Density, radii, a type ramp, elevation and Motion Tokens. Token names are a public contract (ADR-0014).
- Operating-system-like Themes (Fluent-like, macOS-like) may come later as Theme data, with no code.

### Icons

- Icons are an icon font drawn through the core glyph atlas, so they are crisp from M1 and need no vector renderer.
- The default set is Lucide (ISC license). The icon font is a Token, so a Theme can change the set.
- The Icon Component takes an icon name. Its Slot accepts any Element, for images now and vector icons once `Gooey.Vector` exists.

### Text Box

- Plain text only, single-line and multi-line, built on the core Text editing milestone (IME, caret, selection, clipboard).
- Placeholder, password mode (masked, copy disabled), maximum length, read-only, undo and redo, and scrolling.
- The multi-line Text Box is the base for the Chat Composer in the Chat List spec (`docs/specs/chat-list/spec.md`).

### Collections

- List Box and Tree View are virtualized by default through the core M3 virtualized list and bind to a Signal Collection.
- Tree View flattens its expanded nodes into one virtualized list.
- Both have a Scenario with 100,000 items at 0 bytes allocated per frame, the same gate as the Chat List.

### Overlays

- Overlay Components follow ADR-0022: drawn as Overlays, moving to a borderless operating system window when they do not fit.
- `Dialog.ShowAsync` returns a `ValueTask<TResult>`. A modal Dialog traps focus, runs a `dialog.cancel` Command on Esc, blocks input to the content behind it, and shows as modal in the Automation Tree. Runtime Async is not used, as `AGENTS.md` requires.
- Toast is an in-window message in an Overlay, at a corner set by a Token. Toasts queue. Hover or focus pauses the timeout. Screen readers announce a Toast as a polite live region. Its actions are Commands. Toasts are shown through a replaceable Toast service in the Environment. Operating system notifications belong to the desktop-integration spec.

### Command Palette

- The commands-and-menus spec (`docs/specs/commands-and-menus/spec.md`, Stage 2) keeps the decisions below and adds palette modes, Command arguments and inline Command Risk; it also owns the behavior of Menu, Context Menu and Menu Bar.
- Opened by a `palette.open` Command, bound to Ctrl+Shift+P by default.
- Candidates and their ranks come from a public `ICommandPaletteProvider` Strategy. The built-in provider does fuzzy matching over each Command's name and XML summary and lists recent Commands first. It moves onto the shared `ITextMatcher` of `docs/specs/text-display-helpers/spec.md` in that spec's Stage 2. System-one 07 adds a provider that wraps the built-in one.
- Each row shows the Command's Key Binding. Command Risk asks before a risky Command runs.

### Strings

- Text built into Components (empty states, button captions, names of icon-only buttons) comes from an `IComponentStrings` value in the Environment, with an English default. Apps replace it or load `.resx` resources, which work under NativeAOT. It is added before 1.0 because adding it later would break the API (ADR-0023).

### Glossary

- `CONTEXT.md` gains Command Palette, Toast and Gooey Theme. Behavior names such as Pressable are API names, not glossary terms.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what an app, user or Agent can observe**: drawn output, the Automation Tree, frames and allocations. It never reaches into a Component's or Behavior's internal state, so internals can be rewritten without breaking tests.
- **The headless window in `Gooey.Testing` is the main seam**, the same as in the core spec. A test mounts a Component, sends Input Events, invokes Commands and steps the Animation Clock, then asserts on the Automation Tree, the golden-image grid and the Frame Timeline.
- **Behaviors are tested through the same seam**, attached to a bare Box. This also proves that third-party Components can use them.
- **The recording backend** checks damage regions and quads exactly where that matters, for example that hovering a Button redraws only that Button.
- **Fakes through public Strategies only**: tests pass a fake `ICommandPaletteProvider` or `IComponentStrings` through the Environment. No test-only hooks.
- **Golden images**: one test definition per Component generates the whole grid (states, Style Variants, Theme Variants, Densities, both directions). Images are rendered on WARP and compared with a small per-pixel tolerance. PNGs live under `tests/`, with Git LFS once they total more than 50 MB.
- **Scenarios** run through the same seam with Performance Budgets (ADR-0012): dense screens of each Component, and 100,000-item List Box and Tree View.
- **Analyzer tests** check the lambda warning from its inputs, like the core generator tests.
- **Prior art**: the core spec's headless window, recording backend and generator tests, and the allocation measurement and Scenario shape of the Chat List spike in `docs/specs/architecture-spikes/`.

## Out of Scope

- Chat List (`docs/specs/chat-list/spec.md`), Data Grid (`docs/specs/data-views/spec.md`), Date Picker and Color Picker: their own specs, built on this one.
- The Property Grid (developer-tools) and the Density picker (density): built on these Components in their own specs.
- Rich text editing: `docs/specs/rich-text-editing/spec.md`.
- Spell-check in the Text Box: a later ticket, because it needs an operating system service. It uses the `ISpellChecker` Strategy of `docs/specs/rich-text-editing/spec.md`.
- Operating-system-like Themes: later, as Theme data.
- Vector icons: wait for vector Stage 2 (Vector Image in the Icon Slot) and Stage 5 (SVG icon sets as a Token), `docs/specs/vector/spec.md`.
- Operating system notifications: desktop-integration.
- UI Documents (ADR-0013) describing these Components: `docs/specs/ui-documents/spec.md`.

## Further Notes

- Waves 2 and 3 are ticketed when they become next; Wave 1 is ticketed first.
- Larger Components are grouped into category specs, agreed with the author on 2026-11-28, in this order:
  1. Identity and reactions: Avatar, Avatar Group, Presence, Persona Card, Emoji Picker, Reaction Chips (`docs/specs/identity-and-reactions/spec.md`).
  2. Data views: Data Grid, Table, Tree Grid (`docs/specs/data-views/spec.md`).
  3. Forms and flows: Form, Field, Form layout, Inline Validation, Wizard, Stepper. The Element Reviewer's wizard builds on the Wizard (`docs/specs/forms-and-flows/spec.md`).
  4. Commands and menus: Context Menu, Command Palette, Menu, Menu Bar, Toolbar, Command Bar, Shortcut Overlay. Wave 3 keeps these Components for timing; their behavior is specified there (`docs/specs/commands-and-menus/spec.md`).
  5. App shell and navigation: App Shell, Navigator, Status Bar, Navigation View, Breadcrumb, Pager, Tab Strip (`docs/specs/app-shell-and-navigation/spec.md`).
  6. Advanced inputs: Search Box, Autocomplete, Tag Box, Password Box, Inline Edit, Masked Box, Verification Code, Phone Box, Money Box, Range Slider, Rating, Segmented Control, Chip Group, Tree Select, Transfer List, Query Box, Shortcut Recorder, File Drop Zone, File Path Box, Knob (`docs/specs/advanced-inputs/spec.md`).
  7. Alerts and feedback: Message Box, Info Bar, Skeleton, Empty State, Notification Center (`docs/specs/alerts-and-feedback/spec.md`).
  8. Date and time: Calendar, Date Picker, Time Picker, Date Time Picker, Date Range Picker, Duration Box, Relative Time (`docs/specs/date-and-time/spec.md`).
  9. Color: Color Picker, Color Field, Swatches, Eyedropper, Gradient Editor, Contrast Checker, and the core color model of ADR-0027 (`docs/specs/color/spec.md`).
  10. Charts: Sparkline, Line, Bar, Area, Heatmap, Pie and Donut, Scatter, Histogram, Gauge, KPI Tile, Strip Chart.
  11. Code and text views: Text Buffer, Text View, Code Editor, Diff Viewer, Log Viewer, Hex Viewer, JSON Viewer, and the shared Find and Replace Bar and Syntax Highlighter (`docs/specs/code-and-text-views/spec.md`).
  12. Rich text editing: Rich Text Box, rich Chat Composer mode, Document Editor, Formatting Toolbar and Inline Menus, on one Schema and Step engine in `Gooey.RichText`, reusing the Markdown View's renderers and the Find and Replace Bar of category 11 (`docs/specs/rich-text-editing/spec.md`).
  13. Viewers and canvas: Pan and Zoom, Image Viewer, Infinite Canvas, Diagram Surface, Node Graph Editor, PDF Viewer, and the shared Undo Stack (`docs/specs/viewers-and-canvas/spec.md`).
- Categories 14 to 26 were added on the same day from a second round of suggestions, keeping only the ones the author starred:
  14. Layout and docking: Dock Layout, Dashboard Grid, Drawer, Adaptive Layout, Overflow Bar, Accordion, Wrap Panel (`docs/specs/layout-and-docking/spec.md`).
  15. Settings and preferences: Settings Page, Settings Row, Key Binding Editor, Theme Gallery, About dialog, and the settings model and store (`docs/specs/settings-and-preferences/spec.md`).
  16. Files and documents: File Browser, Path Bar, Transfer List.
  17. Agents (renamed from AI and Agent UI): Tool Call Card, Approval Prompt, Proposed Changes Card, Run Tree, Run Timeline, Run Controls, Approval Inbox, and later Agent Roster, Task Board, Usage Meters, Tool Permission Matrix, Agent Editor, Message Flow, Artifacts Panel, Run Replay and Compare, Checkpoint Tree, Workflow Graph. The Approval Prompt shares its rule with the Message Box's Command Risk confirmations: only the user answers (`docs/specs/agents/spec.md`).
  18. Collections and boards: Item Grid, Sortable List, Kanban Board, and the in-app drag-and-drop model (Drag Session, Drop Target, Reorderable, Move Handler) that they share (`docs/specs/collections-and-boards/spec.md`).
  19. Text display helpers: Highlighted Text, Truncated Text, Expandable Text, the Text Matcher, and the core Truncation Strategy with `text-overflow` and `line-clamp` (`docs/specs/text-display-helpers/spec.md`).
  20. Onboarding and help: Guided Tour, Teaching Tip, Key Glyph.
  21. Collaboration: Comment Thread, Comment Anchors, Comment Margin, Live Cursors, Remote Selections, Collaborator Bar, and the Yjs adapter (`docs/specs/collaboration/spec.md`).
  22. Planning and scheduling: Scheduler, Recurrence Editor, Gantt Chart, and the shared Time Axis (`docs/specs/planning-and-scheduling/spec.md`).
  23. Media and audio: Playback Session, Voice Message, Mini Player, Voice Recorder, Audio Level Meter and Recording Indicator, extending the Audio Player of the media spec (`docs/specs/media/spec.md`), with the `Gooey.Chat.Media` bridge (`docs/specs/media-and-audio/spec.md`).
  24. Creative and pro-tool controls: Scrub Field, Tool Palette, Curve Editor, Easing Editor, Layers Panel, Rulers and Guides, Snap Service, Keyframe Timeline, Transport Bar, and the core `IPointerLock` and `Curve` (`docs/specs/creative-and-pro-tool-controls/spec.md`).
  25. Monitoring and live status: Status Indicator, Animated Number, Live Value, Status History Bar, Status Board, and the open Status registry, like Presence (`docs/specs/monitoring-and-live-status/spec.md`).
  26. Touch, kiosk and hardware panels: Numeric Keypad and PIN Pad, On-screen Keyboard.
  27. Review and inspection: Image Surface, Image Diff View, Before/After Slider, Synced Compare Viewport, Pixel Loupe, Annotation Pin Layer, Performance HUD, and the tool Components of `Gooey.Inspection` that the Element Reviewer and the Inspector are built from (`docs/specs/review-and-inspection/spec.md`).
- When Wave 1 tickets are written, the "not yet written" blocker lines in density 05, developer-tools 01 and 03, markdown 08 and system-one 07 are rewritten to name the wave or ticket that gates them.
- `docs/humans/06-styling-and-themes.md` is updated for the `StyleVariant` struct, and a guide section on built-in Components and public Behaviors is added in the same change as the first Wave 1 code.
