# Gooey

A high-performance UI framework for .NET that owns its own windowing, input and rendering. It targets large, data-heavy applications such as chat clients and agentic applications, and interface-based games, where every UI element must be customizable in both look and behavior.

## Language

### Building blocks

**Element**:
A single unit of UI in the tree, with a position, a size, an appearance and interaction logic.
_Avoid_: Widget, control, view, node

**Component**:
A reusable, named kind of Element that pairs default Behaviors with a default Visual, such as Button or Chat List.
_Avoid_: Control, template, widget class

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

### Animation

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
The time source of a window's Animations, which can be paused, slowed or stepped by hand.
_Avoid_: Timer, ticker

### Windows

**Window Chrome**:
Everything around a window's content that belongs to the window itself: the Title Bar, the borders and the caption buttons.
_Avoid_: Decorations, frame, non-client area

**Chrome Mode**:
Who draws a window's Window Chrome: the operating system (Native), the app around the operating system's caption buttons (Extended), or the app alone (Custom).
_Avoid_: Window style, frame mode, decoration mode

**Chrome Role**:
A label on an Element that tells the operating system what that part of the window is, such as a Caption to drag by, a Close Button, a Resize Border, or Client content.
_Avoid_: Hit-test region, drag region, non-client role

**Overlay**:
A layer drawn above a window's content, inside the same window, that holds popups such as menus, dropdowns and tooltips.
_Avoid_: Adorner, popup layer, portal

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

### Generated UI

**UI Document**:
A data description of a tree of Components, with their properties, Slots, Style Variants and Command bindings, that an LLM can write and read.
_Avoid_: View definition, markup, template, layout file

**UI Patch**:
A small change to a UI Document that adds, replaces or removes one part of it.
_Avoid_: Diff, delta, update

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

### Performance

**Performance Budget**:
The limit a Scenario must stay within, such as a p99 frame time or zero allocations per frame.
_Avoid_: Target, SLA, threshold

**Scenario**:
A repeatable, measured use of real Components, such as scrolling a long Chat List or streaming an Agent response.
_Avoid_: Benchmark case, test case, workload

### Packaging

**Extension**:
A package that adds Components, Behaviors, Commands, Styles or Themes to an app.
_Avoid_: Plugin, add-on, module
