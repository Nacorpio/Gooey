# Gooey

A high-performance UI framework for .NET that owns its own windowing, input and rendering. It targets large, data-heavy applications such as chat clients and agentic applications, and interface-based games, where every UI element must be customizable in both look and behavior.

## Language

### Building blocks

**Element**:
A single unit of UI in the tree, with a position measured from its parent, a size, an appearance and interaction logic.
_Avoid_: Widget, control, view, node

**Layout**:
What a window or an Element uses to measure and place its children, through the public measure-and-arrange protocol, which apps and Extensions implement too. Not to be confused with a Dock Layout or a Named Layout, which are arrangements the user makes.
_Avoid_: Layout manager, layout engine, panel type

**Virtualized Element**:
An Element whose children are built for the items a Layout reads and reused for the others, so a list of 100,000 items costs what the items in view cost. It is made with `MountVirtual`, and its Layout (such as the Virtual List Layout) decides which items are read, from the Viewport of the scrolling ancestor.
_Avoid_: Recycler, item pool, virtual list control

**Flow Direction**:
Which side of the screen the start of a line is on in a subtree: standard, as in Latin script, or mirrored, as Arabic and Hebrew read. Layouts speak of start and end only, so one layout serves both.
_Avoid_: Reading order, text direction, right-to-left mode

**Positioning**:
How an Element is placed: static (by its parent's Layout), relative (as static, then shifted by its offsets), absolute (by its offsets within the nearest positioned ancestor, taking no room in its parent's Layout) or fixed (by its offsets within the window). Offsets are logical: start, top, end and bottom.
_Avoid_: Float, anchor, dock

**Stacking Order**:
Which Element is drawn over which. Positioned Elements are drawn over those that are not; a z-index puts an Element and its subtree in a layer that is drawn behind the layers of a higher z-index and in front of those of a lower one, across subtrees, as CSS stacking contexts do.
_Avoid_: Depth, layer order, z-order

**Box**:
The primitive rectangle Element: a filled rectangle with rounded corners, drawn as one quad. Not to be confused with Components whose names end in "Box", such as Text Box.
_Avoid_: Rectangle, panel, div

**Text**:
The primitive text Element: text in one font, size and color, broken into Lines, shaped with HarfBuzz and drawn as one Glyph Run for each Line, or as several where its Fallback Chain draws characters its font lacks. Not to be confused with the Text Box Component, which edits text.
_Avoid_: Label, text block, run

**Group**:
The primitive Element that draws nothing and only holds child Elements, so they can be moved or removed as one. Not to be confused with the Tab Group.
_Avoid_: Container, fragment, wrapper

**Image**:
The primitive Element that draws one Picture, scaled to its rectangle with rounded corners, as one textured quad. Not to be confused with the Image Viewer, Image Surface, Vector Image and Animated Image, which are Components.
_Avoid_: Picture box, bitmap element, img

**Picture**:
The pixels of one raster image, given by the app or decoded from an encoded file, which any number of Images show and a backend keeps once on the GPU.
_Avoid_: Bitmap, texture, image source

**Glyph Run**:
Shaped glyphs of one Line of a Text in one font face in a frame's draw list, each a glyph index placed at a pen position on the baseline, drawn from the Glyph Atlas.
_Avoid_: Text run, shaped string

**Line**:
The part of a Text drawn on one baseline. A Line ends at an explicit line break, or where the Text does not fit its width.
_Avoid_: Row, visual line

**Line Breaker**:
The replaceable rule that says where the Lines of a Text may end. The built-in one follows Unicode line breaking (UAX 14).
_Avoid_: Word wrapper, hyphenator

**Fallback Chain**:
The ordered list of font families, resolved against the operating system's font list, that draw the characters the font of a Text lacks, and its emoji.
_Avoid_: Font stack, substitution list

**Color Glyph**:
A glyph that a color font, such as an emoji font, draws as a picture in its own colors, which the Text color never tints.
_Avoid_: Emoji bitmap, colored character, icon glyph

**Glyph Atlas**:
The textures that hold the glyphs drawn lately: the coverage of plain glyphs, per size and quarter-pixel position, on a coverage page, and each Color Glyph, per size, on color pages. A glyph is rasterized when it is first drawn; when the pages are full, glyphs not drawn recently are evicted to make room.
_Avoid_: Font texture, glyph cache

**Damage**:
The regions of a window, in whole pixels, that a frame changed since the frame before, which are all a backend redraws.
_Avoid_: Dirty rectangle, invalid area

**Component**:
A reusable, named kind of Element that pairs default Behaviors with a default Visual, such as Button or Chat List.
_Avoid_: Control, template, widget class

**Hot Reload**:
Applying a code change to a running debug build through .NET, after which Gooey unmounts each affected Component and mounts it again.
_Avoid_: Live reload, hot swap, refresh

**Behavior**:
The interaction logic of an Element: it owns the Element's interaction state and responds to Input Events, and it never draws.
_Avoid_: Handler, controller, logic

**Visual**:
How an Element looks for a given interaction state; it never responds to input.
_Avoid_: Skin, template, renderer

### State

**Signal**:
A piece of app state that Elements read; when it changes, only the Elements that read it update. A change made from any thread takes effect at the next frame.
_Avoid_: Observable, property, state variable, binding

**Binding**:
A connection that applies each value of a Signal to a property of an Element, until the Element or the Component that made it is gone.
_Avoid_: Data binding, watcher

**Signal Collection**:
A list of values held in Signals that reports each insert, removal and move on its own, so long lists such as a Chat List update only the items that changed.
_Avoid_: Observable collection, reactive list

**Environment**:
The values a subtree can read without passing them through every Component, such as the Theme, services and the Command registry.
_Avoid_: Context, ambient values, scope, dependency injection

### Customization

**Part**:
A named region of a Component that can be styled on its own, such as a Button's Root, Label or Icon.
_Avoid_: Sub-element, piece, child

**Slot**:
A place in a Component where any Element can be inserted in place of the default content.
_Avoid_: Content presenter, placeholder

**Style**:
The appearance settings for one Part in one interaction state.
_Avoid_: Look, appearance rule

**Style Variant**:
A named look of a Component that is chosen by name, such as a Button's primary, secondary or danger; the Component's author defines which Style Variants exist, and each Theme defines how they look.
_Avoid_: Flavor, kind, appearance, class

**Token**:
A named theme value, such as an accent color, a spacing step, a corner radius or a font.
_Avoid_: Resource, variable, constant

**Theme**:
A complete set of Token values, applied to the whole app or to one subtree, which can inherit from a base Theme and override only some of its Tokens.
_Avoid_: Skin, palette

**Gooey Theme**:
The built-in base Theme that every built-in Component is styled by and that other Themes inherit from.
_Avoid_: Default skin, base style

**Density**:
How much space the UI uses between and inside Elements, chosen by the user for the whole app or one subtree without changing text size: compact, normal, roomy, or a Density that an app, Extension or Theme registers.
_Avoid_: Spacing mode, size mode, zoom (zoom is **UI Scale**)

**UI Scale**:
A multiplier, chosen by the user, on top of the monitor's DPI scale that makes everything in the app larger or smaller together, including text, and combines with Density and the system text size.
_Avoid_: Zoom level, magnification, DPI override

**Theme Variant**:
One version of a Theme for a display condition, such as light, dark or high contrast.
_Avoid_: Mode, color scheme, flavor

### Input

**Input Event**:
One user input that reaches an Element, such as a pointer move, a key press or an IME composition step.
_Avoid_: Message, signal

**Interceptor**:
Logic attached to an Element that sees an Input Event before the Element's Behaviors and either handles it or lets it continue.
_Avoid_: Middleware, preview handler, filter

**Command**:
A named user intent, such as Message.Send, that is independent of the input that triggers it.
_Avoid_: Action, shortcut, key binding

**Command Risk**:
How much harm a Command can do if run by mistake, from safe and read-only to destructive, which decides whether an agent needs the user's confirmation to run it.
_Avoid_: Danger level, permission level, severity

**Key Binding**:
A mapping from a key combination to a Command, which users and Extensions can change.
_Avoid_: Shortcut, hotkey

**Command Palette**:
The searchable list of every Command an app offers, opened by a Key Binding.
_Avoid_: Quick open, command bar, launcher

### Rich content

**Markdown View**:
A Component that renders Markdown as native Elements and keeps rendering correctly while the text is still streaming in.
_Avoid_: Markdown control, Markdown viewer, rich text box

**Markdown Parser**:
The parser of `Gooey.Markdown` that reads Markdown block by block as it streams in, and re-parses only the last, still-open block; a closed block never changes again.
_Avoid_: Markdown reader, Markdown renderer

**Vector Image**:
A Component that shows an SVG image or a Lottie animation as vector paths, so it stays sharp at any size and DPI.
_Avoid_: SVG control, Lottie player, vector view

**Path**:
A shape made of lines and curves that the renderer can fill, stroke or clip by, the building block of SVG, Lottie, charts and clip paths.
_Avoid_: Geometry, shape, outline

### Terminal

**Terminal Surface**:
A Component that draws a grid of text cells with colors, emoji, symbols and images, and a scrollback, but knows nothing about commands or processes.
_Avoid_: Console control, terminal widget, text console

**Console**:
A Component on a Terminal Surface that takes typed commands, runs them as Commands, and shows their output.
_Avoid_: REPL, command line, prompt

**Shell Host**:
A Component on a Terminal Surface that runs a real shell process through a pseudo-terminal and shows its output.
_Avoid_: Terminal emulator, PTY view

### Animation

**Animated Image**:
A Component that plays a frame-based image such as a GIF, advancing its frames as an Animation on the window's Animation Clock.
_Avoid_: GIF player, animated picture, sprite

**Animation**:
A change of an Element's value over time or over progress, from a start value to a target, which a newer Animation on the same value can take over.
_Avoid_: Tween, effect, storyboard

**Transition**:
An Animation that runs automatically when a Style value changes, instead of the value jumping.
_Avoid_: Implicit animation, state animation

**Spring**:
An Animation driven by stiffness and damping instead of a fixed duration, which keeps its velocity when its target changes.
_Avoid_: Physics animation, elastic easing

**Timeline**:
A composition of Animations that run in sequence, in parallel or staggered.
_Avoid_: Storyboard, sequence, choreography

**Motion Token**:
A Token for motion: a duration, an easing or a Spring setting.
_Avoid_: Animation preset, timing variable

**Animation Clock**:
The time source of a window's Animations and Wake-ups, which can be paused, slowed or stepped by hand.
_Avoid_: Timer, ticker

**Wake-up**:
A request to an Animation Clock to run work on the UI thread at a time, at the start of a frame, without switching the window to the Continuous Render Mode.
_Avoid_: Timer, interval, timeout, callback timer

### Media

**Video**:
A Component that plays a video without controls, such as an inline chat clip.
_Avoid_: Media element, clip view, video control

**Video Player**:
A Video with playback controls and captions.
_Avoid_: Media player, video control

**Audio Player**:
A Component that plays audio without video, such as a voice message, with a waveform and a seek bar.
_Avoid_: Voice note player, sound control

**Media Source**:
Where a Video or Audio Player reads its bytes from, supplied by the app.
_Avoid_: Stream, URL, media file

**Poster Frame**:
The still image a Video shows while it is not playing.
_Avoid_: Thumbnail, preview image, placeholder

### Chat

**Chat List**:
A Component that shows a conversation as a virtualized list of messages, sticking to the newest message and loading history as the user scrolls.
_Avoid_: Message list, chat view, timeline

**Chat Composer**:
A Component where the user writes and sends a message, built on the multi-line Text Box.
_Avoid_: Chat input, message box, compose box

**Message Source**:
Where a Chat List loads pages of messages from, supplied by the app.
_Avoid_: Message provider, history loader, feed

**Message Template**:
The rule that picks the Visual for each kind of message in a Chat List.
_Avoid_: Message renderer, item template, cell

**Overflow**:
What an Element does with content outside its rectangle: draws it, clips it, including rounded corners, or clips it and lets the app scroll it by a Scroll Offset.
_Avoid_: Mask, crop, viewport mode

**Scroll Offset**:
How far the content of a scrolling Element is moved, along its flow and down. It is kept inside the content, and moving it measures and arranges nothing.
_Avoid_: Scroll position, scroll top, scroll left

**Sticky**:
A Positioning that keeps an Element at an offset from the edge of its scrolling ancestor while its parent is in view, so a heading stays at the top of its section.
_Avoid_: Pinned, fixed header, frozen

**Scroll Anchor**:
The visible message, and its offset in the viewport, that a Chat List keeps in place when content above or around it changes.
_Avoid_: Scroll lock, scroll position, pin

### Identity

**Avatar**:
A Component that shows a person as their picture, or their initials on a stable color, or an icon.
_Avoid_: Profile picture, user image, portrait

**Avatar Group**:
Several Avatars shown overlapping, with a chip counting the people not shown.
_Avoid_: Avatar stack, facepile

**Presence**:
Whether a person is available, such as online, away or busy, shown on their Avatar with both a color and a shape; apps, Extensions and Themes can register their own statuses.
_Avoid_: Status dot, online indicator, availability

**Persona Card**:
A card with a person's details and actions, shown when the user hovers or opens their Avatar.
_Avoid_: Profile card, hover card, contact card

**Emoji Picker**:
A Component for searching and choosing an emoji, including the app's Custom Emoji.
_Avoid_: Emoji panel, emoji keyboard

**Reaction Chip**:
An emoji with a count under a message, which the user toggles to add or remove their reaction.
_Avoid_: Reaction button, reaction pill

**Custom Emoji**:
An emoji supplied by the app, usually an image from a chat service, shown next to Unicode emoji.
_Avoid_: Sticker, server emoji, emote

### Data views

**Data Grid**:
A Component that shows the app's records as rows and typed columns, virtualized in both directions, with sorting, selection, editing, filtering and grouping.
_Avoid_: Data table, spreadsheet, list view

**Table**:
A read-only preset of the Data Grid for small and medium data, with a denser look and no column moving.
_Avoid_: Simple grid, static table

**Tree Grid**:
A Data Grid whose rows form a hierarchy that the user expands and collapses.
_Avoid_: Tree list, tree table

**Data Grid Source**:
Where a Data Grid gets its rows from, and where they are sorted, filtered and paged: in memory or on the app's server.
_Avoid_: Data provider, grid adapter, backing store

**Aggregator**:
A rule that summarizes a column over a group or the whole grid, such as a sum or an average.
_Avoid_: Summary function, total, rollup

### Forms

**Form**:
A Component that binds the app's record to its Fields, tracks what changed, was visited and is valid, and submits through a Command.
_Avoid_: Form view, data form, edit form

**Field**:
One input in a Form with its label, help text, required marker and validation message.
_Avoid_: Form control, form item, input row

**Validator**:
A rule, synchronous or asynchronous, that decides whether a Field's value or a Form's values are valid and says why not.
_Avoid_: Validation rule, checker, constraint

**Display Policy**:
The rule that decides when a Field's validation errors become visible, such as after the Field first loses focus.
_Avoid_: Validation mode, error timing

**Wizard**:
A Component that leads the user through Wizard Steps one at a time, with Back, Next, Skip and Finish.
_Avoid_: Assistant, multi-step form, guided flow

**Wizard Step**:
One page of a Wizard, with its content, a validation gate and an optional condition that decides whether it is shown.
_Avoid_: Wizard page, stage, screen

**Stepper**:
A Component that shows progress through a series of steps, inside a Wizard or on its own.
_Avoid_: Progress steps, breadcrumb, step indicator

### Menus

**Command Item**:
A Behavior that presents a Command as a menu row, a palette row or a toolbar button, with its name, icon, Key Binding, enabled and checked state and Command Risk.
_Avoid_: Menu item model, action item, command button

**Context Menu**:
A menu of Commands for the Element under the pointer or in focus, opened by a right-click, the Menu key, Shift+F10 or a long press.
_Avoid_: Right-click menu, popup menu, shortcut menu

**Context Menu Provider**:
A rule that adds items to Context Menus, from an Element, one of its ancestors or an Extension.
_Avoid_: Menu contributor, menu handler

**Palette Mode**:
A kind of search in the Command Palette, chosen by a prefix such as `>` for Commands.
_Avoid_: Palette scope, search provider, prefix handler

**Toolbar**:
A row of Command Items that moves the ones that do not fit into a "More" menu.
_Avoid_: Button bar, tool strip, action bar

**Command Bar**:
A Toolbar with primary Commands shown and secondary Commands kept in its "More" menu.
_Avoid_: App bar, ribbon

**Shortcut Overlay**:
A layer that shows the Key Bindings of the Commands on screen, opened by holding Ctrl or pressing `?`.
_Avoid_: Shortcut hints, keyboard cheat sheet, key tips

### Navigation

**App Shell**:
An optional layout Component that frames a window with Title Bar, Navigation, Content, Details Pane and Status Bar regions.
_Avoid_: Main window, layout root, scaffold, Inspector (for the Details Pane region)

**Navigator**:
The service that holds an app's Routes, its back and forward history and the current Route.
_Avoid_: Router, navigation service, frame

**Route**:
A place in the app that the Navigator can go to, declared as data.
_Avoid_: Page, path, URL

**Navigation View**:
A sidebar of items bound to Routes that collapses to an icon rail and then to an overlay on narrow windows.
_Avoid_: Sidebar, nav pane, drawer

**Status Bar**:
The strip at the bottom of a window that shows the app's state in items that can act and overflow by priority.
_Avoid_: Status strip, footer, info bar

**Tab Strip**:
A row of document tabs that the user opens, closes, pins and reorders.
_Avoid_: Document tabs, tab bar, tab well

**Breadcrumb**:
A row of path segments that shows where the user is and lets them move up or across.
_Avoid_: Path bar, address bar, trail

**Pager**:
A Component that moves through pages of results.
_Avoid_: Pagination, page navigator, paginator

### Layout

**Dock Layout**:
A user-arrangeable workspace of a Document Area and Tool Panes, split, tabbed, auto-hidden, floated or torn off, and saved as Named Layouts.
_Avoid_: Docking manager, window manager, workspace

**Document Area**:
The middle of a Dock Layout, holding the Tab Groups of open documents.
_Avoid_: Editor area, document well

**Tool Pane**:
A pane of a Dock Layout that serves the documents, such as an explorer or an output view, and can auto-hide.
_Avoid_: Tool window, panel, side bar

**Tab Group**:
A set of panes in one place of a Dock Layout, shown as a Tab Strip.
_Avoid_: Tab well, pane group, notebook

**Compass Guide**:
The targets shown while dragging a pane, which say where it will dock.
_Avoid_: Dock indicator, drop target, docking diamond

**Named Layout**:
A saved Dock Layout arrangement, such as "Edit" or "Debug", that the user switches to with a Command.
_Avoid_: Perspective, workspace preset, profile

**Dashboard Grid**:
A grid of tiles that users drag and resize, with other tiles moving out of the way.
_Avoid_: Widget board, tile layout

**Drawer**:
A panel that slides in from an edge of a window or container, modal or inline.
_Avoid_: Sheet, side panel, flyout

**Size Class**:
The compact, medium or expanded class of a container's width, read from the Environment.
_Avoid_: Breakpoint, screen size, media query

**Overflow**:
The Behavior that moves items that do not fit into a "more" Menu, by priority.
_Avoid_: Collapse, chevron menu, hidden items

### Collections

**Drag Session**:
One drag from the moment a Draggable passes the drag threshold until the drop or Esc, carrying a Drag Payload and the allowed Effects.
_Avoid_: Drag operation, drag state

**Drag Payload**:
The data a Drag Session carries, in one or more typed formats, kept in-process inside one window.
_Avoid_: Drag data, data object

**Drop Target**:
The Behavior that accepts some Drag Payload formats and picks the Effect (move, copy or link) for a drop.
_Avoid_: Drop zone, drop area

**Reorderable**:
The Behavior that lets users reorder a collection's items and move them between collections, by drag or keyboard.
_Avoid_: Sortable behavior, drag-reorder

**Move Handler**:
The app's callback that accepts or refuses a move after it is shown; a refused move animates back.
_Avoid_: Drop handler, move callback

**Item Grid**:
A Component that shows a collection as a virtualized grid of tiles, with groups, zoom and marquee selection.
_Avoid_: Tile view, icon view, gallery

**Sortable List**:
A List Box preset with drag handles and Reorderable on.
_Avoid_: Reorder list, drag list

**Kanban Board**:
A Component that shows cards in columns and lets users move cards between columns.
_Avoid_: Task board (that is the Agents view built on it), board view

### Settings

**Setting**:
One user preference declared in a typed settings record, with a key, type, default, risk and schema, read as a Signal.
_Avoid_: Option, preference, config value

**Settings Store**:
The Strategy (`ISettingsStore`) that loads, saves and watches settings, by default one JSON file per user.
_Avoid_: Config file, preferences store, registry

**Settings Scope**:
A layer that can set a Setting: default, user or workspace; the highest one that sets it wins.
_Avoid_: Level, profile, layer

**Policy Lock**:
A machine policy, read from Group Policy, that fixes a Setting so nobody can change it.
_Avoid_: Managed setting, admin override

**Settings Page**:
The page generated from the settings schema, with sections, search, deep links and instant apply.
_Avoid_: Options dialog, preferences window

**Settings Row**:
A row with an icon, a header, a description and a control, in the Windows 11 card style.
_Avoid_: Settings card, option row

### Feedback

**Info Bar**:
A banner with a severity, inline or below the Title Bar, that stays until it is dismissed or its problem is solved.
_Avoid_: Banner, alert bar, notification bar

**Skeleton**:
Placeholder shapes shown while content loads, matching the layout of the content to come.
_Avoid_: Placeholder, shimmer, loading ghost

**Empty State**:
What a region shows when it has nothing to show, explaining why and what the user can do.
_Avoid_: Blank slate, no-data view, zero state

**Message Box**:
A modal question or notice with buttons, which the app awaits for the user's answer.
_Avoid_: Alert, confirm dialog, popup

**Notification Center**:
A panel of past notifications with unread counts, marking read and do not disturb.
_Avoid_: Inbox, activity feed, notification list

### Inputs

**Suggestion Source**:
Where an input's suggestions come from, local or remote, supplied by the app.
_Avoid_: Data provider, completion provider, lookup

**Trigger**:
A character, such as `@`, `#` or `:`, that starts suggestions at the caret in a text input.
_Avoid_: Prefix, activator, hotkey

**Chip**:
A small removable or toggleable item, such as a tag, a filter or a recipient.
_Avoid_: Pill, token, lozenge

**Tag Box**:
A text input that turns entries into Chips, with suggestions.
_Avoid_: Token field, multi-select input, recipient box

**Segmented Input**:
Input split into fixed parts, such as a one-time code or a masked value, that the caret, paste and Backspace move across.
_Avoid_: Split input, mask field

**Query Box**:
A search input that understands structured `key:value` tokens and produces a filter.
_Avoid_: Advanced search, filter bar, search syntax box

### Date and time

**Calendar**:
A month grid, with year and decade views, for viewing and selecting dates.
_Avoid_: Date grid, month view, calendar control

**Date Picker**:
A segmented date field that opens a Calendar in a Popover.
_Avoid_: Date input, date box, datepicker

**Time Picker**:
A segmented time field that opens a list of times at a fixed step.
_Avoid_: Time input, clock picker, time spinner

**Date Time Picker**:
A Date Picker and a Time Picker that edit one `DateTimeOffset`, with an optional time zone.
_Avoid_: Datetime field, timestamp picker

**Date Range Picker**:
A picker for a start and end date across two months, with presets.
_Avoid_: Period picker, date span picker

**Duration Box**:
A field for a length of time, such as `1h 30m`, shown in the culture's format.
_Avoid_: Timespan input, interval box

**Relative Time**:
Text such as "5 min ago" that updates itself at the next unit boundary, never by ticking.
_Avoid_: Time ago, humanized time, live timestamp

**Date Parser**:
A Strategy that turns free text such as "next fri" into a date for a picker.
_Avoid_: Natural date parser, date recognizer

### Windows

**Window Chrome**:
Everything around a window's content that belongs to the window itself: the Title Bar, the borders and the caption buttons.
_Avoid_: Decorations, frame, non-client area

**Chrome Mode**:
Who draws a window's Window Chrome: the operating system (Native), the app around the operating system's caption buttons (Extended), the app alone (Custom), or nobody, because the window has no Title Bar or borders (Borderless).
_Avoid_: Window style, frame mode, decoration mode

**Chrome Role**:
A label on an Element that tells the operating system what that part of the window is, such as a Caption to drag by, a Close Button, a Resize Border, or Client content.
_Avoid_: Hit-test region, drag region, non-client role

**Overlay**:
A layer drawn above a window's content, inside the same window, that holds popups such as menus, dropdowns and tooltips.
_Avoid_: Adorner, popup layer, portal

**Toast**:
A short message shown in an Overlay of the app's window that disappears on its own.
_Avoid_: Snackbar, notification, alert

**Gadget**:
A small, always-available piece of UI that lives on the desktop in its own borderless window instead of in an app window, such as a clock or an unread counter.
_Avoid_: Widget, desklet, applet

**Data Source**:
A named, registered Signal that a Gadget or a UI Document can bind to, such as the clock or an unread count, read-only unless declared writable.
_Avoid_: Data provider, feed, binding source

**Data Source Risk**:
How sensitive a Data Source is, from Public (such as the clock) through System and Personal to Outbound (such as network access), which decides whether the user is asked before a Gadget or UI Document may use it.
_Avoid_: Permission level, sensitivity, scope

**Desktop Integration**:
The operating system features an app uses beyond its own windows, such as taskbar progress and badges, Jump Lists, notifications and the tray, each exposed as a platform-neutral service.
_Avoid_: Shell integration, OS hooks, native features

**Title Bar**:
The strip at the top of a window that shows its title and caption buttons and by which it can be dragged.
_Avoid_: Caption bar, header, top bar

### Frames

**Render Mode**:
Whether a window draws a new frame only when something visible changes (On Demand) or on every display refresh (Continuous).
_Avoid_: Game mode, loop mode, refresh mode

### Automation

**Automation Tree**:
The UI as seen from outside the app: each Element's role, name, state and the Commands it offers, read by screen readers, tests and AI agents.
_Avoid_: Accessibility tree, UI tree, visual tree

**Automation Snapshot**:
A compact, readable description of part of the Automation Tree at one moment, sized for an agent to reason about.
_Avoid_: Screenshot, dump, UI state

**Agent**:
A program, usually driven by an LLM, that reads the Automation Tree and invokes Commands on behalf of a user.
_Avoid_: Bot, assistant, automation client

**Agent Session**:
The period during which one Agent acts on the UI, from its start to its end, with a mission and a plan of Agent Steps. It is one kind of Agent Run.
_Avoid_: Agent job, conversation

**Agent Step**:
One planned action of an Agent Session, with a state from to come to done.
_Avoid_: Task, action item, tool call

**Agent Badge**:
The expandable indicator in the top-right corner of a window, shown while an Agent controls the UI, that displays the Agent's mission and each step it plans to take.
_Avoid_: Agent indicator, activity badge, agent overlay

### Agents

**Agent Run**:
One Agent's execution of a piece of work, with a state, a parent Run, and tokens and cost that roll up to its ancestors.
_Avoid_: Job, task, execution, session

**Span**:
One unit of work inside an Agent Run, such as a model call, a tool call, a handoff or a wait, of a kind from an open registry.
_Avoid_: Step, event, trace entry

**Run Source**:
The Strategy (`IAgentRunSource`) through which an app's orchestration engine reports Agent Runs and Spans to Gooey.
_Avoid_: Run provider, orchestrator adapter, backend

**Tool Call Card**:
A collapsible card that shows one tool call's name, arguments, state and result.
_Avoid_: Function call bubble, tool message

**Approval Prompt**:
A request for the user to approve or deny one risky Agent action, showing its Command Risk and arguments. Only the user answers it.
_Avoid_: Permission dialog, consent prompt

**Approval Inbox**:
One queue of every pending Approval Prompt from every Agent Run.
_Avoid_: Approval queue, pending list

**Run Tree**:
A tree of Agent Runs and their sub-runs with live state and rolled-up totals.
_Avoid_: Agent tree, job tree

**Run Timeline**:
A zoomable trace of Spans with one lane per Agent.
_Avoid_: Waterfall, trace view, Gantt

### AI providers

**AI Provider**:
A service that runs AI models, such as OpenRouter or System One, which an app registers by a stable ID and asks for by the capability it needs.
_Avoid_: Backend, model service, LLM client

**Credential Source**:
The Strategy (`ICredentialSource`) that supplies the key for an AI Provider, from an environment variable, a credential store or an app backend. A key never appears in logs, exceptions or text output.
_Avoid_: Key store, secret provider, auth handler

**Chat Request**:
A list of text messages sent to a model through an AI Provider (`IAiChatProvider`), answered by one complete reply with its token usage and cost. Settings that only one provider understands travel in the request as that provider's options and are ignored by every other provider.
_Avoid_: Prompt call, completion call, LLM call

**Stream Event**:
One item of a streamed reply (`AiStreamEvent`, a `[Union]` struct): a text, reasoning or tool call delta, the usage, the end (`AiCompleted`) or a failure (`AiFailed`). Text deltas point into a buffer that the stream reuses until the next event.
_Avoid_: Chunk, token event, SSE message

### Generated UI

**UI Document**:
A data description of a tree of Components, with their properties, Slots, Style Variants and Command bindings, that an LLM can write and read.
_Avoid_: View definition, markup, template, layout file

**UI Patch**:
A small change to a UI Document that adds, replaces or removes one part of it.
_Avoid_: Diff, delta, update

**Vocabulary**:
The named set of Components, Data Sources and Commands that the UI Documents of one host may use, from which that host's schema is built.
_Avoid_: Registry, palette, allow-list, catalog

### Observability

**Frame Timeline**:
The record of how long each phase of each recent frame took, and what it allocated.
_Avoid_: Frame log, profiler trace, frame stats

**Flight Recorder**:
The always-kept last few seconds of the Frame Timeline, saved when a frame misses its budget.
_Avoid_: Crash dump, black box

**Invalidation Cause**:
The Element and reason that made part of the UI need layout or drawing again.
_Avoid_: Dirty reason, repaint trigger

**Inspector**:
The separate tool that shows a running app's Element tree, Automation Tree, Styles, input routes and Frame Timeline.
_Avoid_: Debugger, dev tools, visualizer

**Property Grid**:
A Component that lists an object's or an Element's properties with an editor for each, used by the Inspector to change a running app's Elements live.
_Avoid_: Property editor, property sheet, properties panel

**Element Reviewer**:
The tool that shows a newly implemented Component in a set of Scenarios beside a Property Grid, and records a reviewer's opinion of its look through a paged wizard.
_Avoid_: Component gallery, storybook, visual review

**Review Record**:
The saved result of one Element Reviewer review of one version of a Component: what was shown, the answers, edits, measurements, issues and approval.
_Avoid_: Review file, review log, report

**Review Page**:
One page of the Element Reviewer's wizard, asking about one topic of a Component, such as its states or its right-to-left layout.
_Avoid_: Wizard step, question, check

**Proposal**:
The Property Grid edits a reviewer kept during a review, saved in the Review Record as a ready-made change for the Component's next iteration.
_Avoid_: Suggestion, patch, fix

### Code and text

**Text Buffer**:
The piece tree that holds a document's text with a line index and produces Snapshots.
_Avoid_: Document model, text model, rope

**Snapshot**:
An immutable version of a Text Buffer that worker threads read while editing goes on.
_Avoid_: Copy, frozen buffer

**Text View**:
The engine that draws a Text Buffer as virtualized, cached lines with a gutter, decorations, folding and wrap.
_Avoid_: Text area, editor surface

**Code Editor**:
The editable Text View preset with multiple cursors, brackets, folding, sticky scroll and a minimap.
_Avoid_: Code box, source editor

**Syntax Highlighter**:
The Strategy (`ISyntaxHighlighter`) that turns a Snapshot into token spans mapped to syntax color Tokens.
_Avoid_: Lexer, colorizer

**Find and Replace Bar**:
The shared bar that finds and replaces text in the Code Editor, the Markdown View and the Rich Text Box.
_Avoid_: Search box, find dialog

**Diff Viewer**:
A Component that compares two texts side by side or inline, down to changed characters.
_Avoid_: Compare view, diff tool

**Log Viewer**:
A Component that follows an append-only stream of log lines with levels, filters and follow-tail.
_Avoid_: Console, log window

**Hex Viewer**:
A Component that shows bytes as offset, hex and text columns with a data inspector.
_Avoid_: Binary viewer, hex editor

**JSON Viewer**:
A Component that shows JSON as a searchable tree with a raw mode.
_Avoid_: JSON tree, JSON inspector

**Language Service**:
The Strategy (`ILanguageService`) that provides completion, hover, diagnostics and Code Actions for a language.
_Avoid_: Language server (that is one implementation), intellisense

### Rich text

**Schema**:
The declaration of the node types and Marks a rich text document may contain, and where each may appear.
_Avoid_: Document type, grammar

**Mark**:
Formatting applied to a range of inline content, such as bold, italic, code or a link.
_Avoid_: Style run, span style, inline style

**Step**:
One invertible change to a rich text document, with a position map that moves positions across it.
_Avoid_: Operation, delta, patch

**Atom Node**:
An inline or block node, such as a mention, emoji or embed, that the caret treats as one unit.
_Avoid_: Token, chip, widget

**Text Selection**:
A rich text selection between an anchor position and a head position.
_Avoid_: Range selection

**Node Selection**:
A rich text selection of one whole node, such as an Atom Node, an image or a block.
_Avoid_: Object selection

**Cell Selection**:
A rich text selection of a rectangle of table cells.
_Avoid_: Table selection

**Input Rule**:
A registered pattern that turns typed text into structure, such as `# ` into a heading.
_Avoid_: Autoformat, Markdown shortcut

**Inline Menu**:
A suggestion list that opens at the caret on a trigger character, such as `@`, `:` or `/`.
_Avoid_: Mention popup, slash menu

**Rich Text Box**:
A field-sized rich text editor.
_Avoid_: Rich edit, WYSIWYG box

**Document Editor**:
The rich text editor preset for long documents, with virtualized blocks, tables, images and an outline.
_Avoid_: Word processor, page editor

**Formatting Toolbar**:
A Toolbar of rich text formatting Commands whose states follow the selection.
_Avoid_: Format bar, ribbon

### Text display

**Truncation Strategy**:
The Strategy (`ITruncationStrategy`) that decides where text that does not fit is cut and where the ellipsis goes, such as at the end, the middle or before the file name of a path.
_Avoid_: Ellipsis mode, trimming

**Text Matcher**:
The Strategy (`ITextMatcher`) that matches a query against text and returns a score and the matched ranges.
_Avoid_: Fuzzy finder, search algorithm, filter

**Highlighted Text**:
A Component that draws text with its matched ranges marked through a `Match` Part.
_Avoid_: Match text, search highlight

**Truncated Text**:
A Component that shows text with a Truncation Strategy and reveals the full text in a Tooltip when it is cut.
_Avoid_: Ellipsis label, trimmed text

**Expandable Text**:
A Component that clamps text to a number of lines and lets the user show the rest.
_Avoid_: Read more, collapsible text

### Live status

**Status Kind**:
One state in the open Status registry, such as ok, warning or critical, with a color, a shape, Automation text and a severity rank.
_Avoid_: State, level, status code

**Status Indicator**:
A Component that shows a Status Kind as a dot, icon, label or pill.
_Avoid_: Status dot, badge, LED

**Animated Number**:
A Component that shows a number and counts or rolls to each new value.
_Avoid_: Counter, odometer, ticker

**Live Value**:
A Component that shows a value with its age and dims it when it goes stale.
_Avoid_: Fresh value, timestamped value

**Status History Bar**:
A Component that shows past Status Kinds per time slot, with an optional uptime percentage.
_Avoid_: Uptime bar, history strip

**Status Board**:
A Component that shows many Status Indicators in a grid, grouped and rolled up.
_Avoid_: Status page, health grid, wall

**Status Rollup**:
The Strategy (`IStatusRollup`) that combines several Status Kinds into one, "worst of" by default.
_Avoid_: Aggregation, summary status

### Voice and audio

**Playback Session**:
Playback of one Media Source owned by the window's Environment, so it continues when the Element that started it is recycled.
_Avoid_: Player instance, audio session

**Playback Queue**:
The Strategy (`IPlaybackQueue`) that supplies the next Media Source when a Playback Session ends.
_Avoid_: Playlist, autoplay list

**Voice Message**:
A chat-bubble preset over the Audio Player with a played state, a waveform and a transcript.
_Avoid_: Voice note, audio message, audio bubble

**Mini Player**:
A small control for the current Playback Session, shown while its source is out of view.
_Avoid_: Now playing bar, floating player

**Transcriber**:
The Strategy (`ITranscriber`) that turns a voice message into text.
_Avoid_: Speech recognizer, captioner

**Voice Recorder**:
A Component that records a voice message with a live waveform and lets the user review it before sending.
_Avoid_: Audio recorder, mic button

**Audio Level Meter**:
A Component that shows an input or output level on a dBFS scale with peak hold.
_Avoid_: VU meter, volume bar

**Recording Indicator**:
The mark that is always visible while Gooey captures from the microphone.
_Avoid_: Mic light, recording dot

### Collaboration

**Comment Thread**:
A discussion attached to a Comment Anchor: comments with rich text bodies and reactions, and a resolved state.
_Avoid_: Comment, conversation, note

**Comment Anchor**:
What a Comment Thread is attached to, such as a text range, an Element, a canvas point or an image region, kept valid through edits.
_Avoid_: Comment target, attachment point

**Comment Margin**:
A Component that lays out Comment Threads beside the content, aligned to their anchors.
_Avoid_: Comment sidebar, gutter

**Awareness**:
Ephemeral state each collaborator shares, such as cursor, selection and viewport, kept separate from document sync.
_Avoid_: Presence data, ephemeral state

**Live Cursor**:
Another collaborator's pointer, drawn with their name and color.
_Avoid_: Remote pointer, multiplayer cursor

**Remote Selection**:
Another collaborator's selection, highlighted in their color.
_Avoid_: Shared selection

**Collaborator Bar**:
An Avatar Group of who is here, with unread counts and Follow Mode.
_Avoid_: Presence bar, participants list

**Follow Mode**:
A mode in which the local view follows another collaborator's viewport.
_Avoid_: Spotlight, presenter mode

### Scheduling

**Time Axis**:
A shared horizontal scale that maps time to x, with ticks for each zoom level, used by every timeline.
_Avoid_: Time scale, timeline ruler

**Scheduler**:
A Component that shows Schedule Events in day, week, month, agenda and timeline views.
_Avoid_: Calendar view, event calendar, planner

**Schedule Event**:
One event in a Scheduler, with a start and end or all-day range, a time zone, an optional recurrence and resources.
_Avoid_: Appointment, booking, calendar item

**Schedule Rules**:
The Strategy (`IScheduleRules`) that decides which creates, moves and resizes are allowed, where they snap and which conflicts to flag.
_Avoid_: Constraints, validation rules

**Recurrence Rule**:
An RFC 5545 RRULE that says when a Schedule Event repeats.
_Avoid_: Repeat pattern, recurrence pattern

**Recurrence Editor**:
A Component that builds Recurrence Rules from presets and a custom form.
_Avoid_: Repeat picker

**Gantt Chart**:
A Component that shows tasks as bars on a Time Axis beside a Tree Grid, with dependencies.
_Avoid_: Project timeline, task timeline

**Task Dependency**:
A link between two tasks in a Gantt Chart, such as finish-to-start.
_Avoid_: Predecessor link, constraint

**Schedule Calculator**:
The Strategy (`IScheduleCalculator`) that moves dependent tasks and finds the critical path.
_Avoid_: Scheduling engine, solver

### Creative tools

**Pointer Lock**:
The platform seam (`IPointerLock`) that hides the pointer during a drag, wraps it at screen edges and reports relative movement.
_Avoid_: Mouse capture, cursor clipping

**Scrub Field**:
A number field whose value changes when its label is dragged.
_Avoid_: Scrubby slider, drag number, ladder

**Tool**:
A registered mode of interaction, such as select, pan or pen, with a shortcut; exactly one is active at a time.
_Avoid_: Mode, brush

**Tool Palette**:
A Component that shows Tools as buttons with flyouts and spring-loaded shortcuts.
_Avoid_: Toolbox, toolbar

**Curve**:
The core's keyframed curve, with tangents and interpolation, that keyframe Animations can follow.
_Avoid_: Spline, function curve, F-curve

**Curve Editor**:
A Component for editing Curves with tangent handles.
_Avoid_: Graph editor, F-curve editor

**Easing Editor**:
A Curve Editor preset for cubic-bezier easings and Springs.
_Avoid_: Bezier picker, timing function editor

**Layers Panel**:
A Component that lists a document's layers with visibility, lock, thumbnail and reordering.
_Avoid_: Layer list, outliner

**Snap Service**:
The shared service that snaps dragged things to guides, grids, objects and keyframes.
_Avoid_: Snapping engine, magnet

**Keyframe Timeline**:
A Component that shows tracks with keyframes on a Time Axis, with a playhead.
_Avoid_: Dope sheet, animation timeline

**Transport Bar**:
A Component with play, stop, loop, frame stepping and timecode that drives a preview clock.
_Avoid_: Playback controls, player bar

### Color

**Color**:
The core's color value: four floats in extended sRGB with straight alpha (ADR-0027).
_Avoid_: RGBA, color value, brush

**Color Space**:
A way of numbering colors, such as sRGB, Display P3, OKLab or OKLCH, that `Color` converts to and from.
_Avoid_: Color model, color mode

**Authored Color**:
A color together with the Color Space it was written in, such as `oklch(70% 0.1 200)`. It converts to the canonical `Color` and keeps its space for the parser, the formatter and the Color Picker; Elements and Styles store a `Color`.
_Avoid_: Spatial color, color value

**Swatch Set**:
A named list of colors, optionally named and grouped, from the Theme, the document or recent colors.
_Avoid_: Palette, color list

**Color Picker**:
A Component for choosing a color by eye or by value, with an HSV area, an OKLCH mode, sliders, inputs and swatches.
_Avoid_: Color dialog, color chooser

**Color Field**:
A swatch button that opens the Color Picker in a Popover.
_Avoid_: Color button, color input

**Eyedropper**:
A Component that samples a color from the app, or from the whole screen when the app allows it.
_Avoid_: Color sampler, dropper

**Gradient Editor**:
A Component for building linear, radial and conic gradients from stops.
_Avoid_: Gradient picker

**Contrast**:
The core utility that computes WCAG 2.2 contrast ratios and APCA values for two colors.
_Avoid_: Contrast calculator, luminance check

### Viewers and canvas

**Pan and Zoom**:
The viewport Component that moves a camera over content larger than the window, with inertia, zoom limits and an optional minimap.
_Avoid_: Zoom box, scroll viewer, viewport control

**Image Viewer**:
A preset on the Image Surface for viewing photos and images, with fit, 100%, rotation and a gallery strip.
_Avoid_: Photo viewer, picture box

**Infinite Canvas**:
A Component that shows Canvas Items on unbounded world coordinates, with a spatial index, level of detail and editing.
_Avoid_: Whiteboard, board, scene view

**Canvas Item**:
A lightweight item on an Infinite Canvas, stored in struct-of-arrays and drawn directly, given an Element subtree only when visible and readable.
_Avoid_: Shape, node, canvas element

**Diagram Surface**:
An Infinite Canvas with shapes, Connectors, routing and auto-layout.
_Avoid_: Diagram editor, flowchart

**Connector**:
A line between anchor points on two shapes that follows them when they move.
_Avoid_: Edge, arrow, link (links join Ports)

**Node Graph Editor**:
A Diagram Surface whose nodes have typed Ports that users link.
_Avoid_: Node editor, visual scripting view

**Port**:
A typed input or output on a node in a Node Graph Editor.
_Avoid_: Pin, socket, slot

**Connection Rule**:
The public rule that decides whether two Ports can be linked.
_Avoid_: Link validator, port filter

**PDF Viewer**:
A Component that shows PDF documents through PDFium, with thumbnails, outline, links, text selection and search.
_Avoid_: Document viewer, PDF control

**Undo Stack**:
The shared, per-document history of undoable edits, with `edit.undo` and `edit.redo` Commands.
_Avoid_: History, undo manager, command stack

**Transaction**:
A group of edits that the Undo Stack undoes and redoes as one step.
_Avoid_: Batch, compound edit

### Review and inspection

**Image Surface**:
A Component that shows an image with pan and zoom, keeping single pixels sharp at high zoom.
_Avoid_: Image canvas, zoom view

**Image Comparer**:
The Strategy (`IImageComparer`) that compares two images perceptually and reports changed pixels, anti-aliasing and changed regions.
_Avoid_: Differ, pixel matcher

**Diagnostics Overlay layer**:
The layer an app draws above every other Overlay for the Inspector, the Element Reviewer or the Performance HUD, on only while one of them needs it.
_Avoid_: Debug layer, adorner layer

**Annotation Pin**:
A numbered comment marker on a render or a live Element, stored with its image coordinates and an Element Anchor.
_Avoid_: Marker, note, sticky

**Element Anchor**:
The Element path, Part and relative offset that lets a pin follow its Element across layouts.
_Avoid_: Element reference, selector

**Feedback Mode**:
A mode in which app users pin comments on the live screen and send a report through `IFeedbackSink`.
_Avoid_: Bug reporter, feedback tool

**State Matrix Grid**:
A grid of a Component rendered in every combination of interaction state, Style Variant and Theme Variant.
_Avoid_: State gallery, matrix view

**Performance HUD**:
A corner display of frame time, allocations, Invalidation Causes, draw calls and GPU time against the frame budget.
_Avoid_: FPS counter, stats overlay

### Performance

**Performance Budget**:
The limit a Scenario must stay within, such as a p99 frame time or zero allocations per frame.
_Avoid_: Target, SLA, threshold

**Scenario**:
A repeatable, measured use of real Components, such as scrolling a long Chat List or streaming an Agent response.
_Avoid_: Benchmark case, test case, workload

### Packaging

**Extension**:
A package compiled into an app that adds Components, Behaviors, Commands, Key Bindings, Styles, Themes, Data Sources or formatters to it, registered through `AddExtension`.
_Avoid_: Plugin, add-on, module

**Extension Id**:
The stable, unique name of an Extension, such as `unitsnet`, which qualifies the Command ids and UI Document type names it contributes.
_Avoid_: Package name, namespace, prefix
