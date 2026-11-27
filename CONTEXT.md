# Gooey

A high-performance UI framework for .NET that owns its own windowing, input and rendering. It targets large, data-heavy applications such as chat clients, where every UI element must be customizable in both look and behavior.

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

**Token**:
A named theme value, such as an accent color, a spacing step, a corner radius or a font.
_Avoid_: Resource, variable, constant

**Theme**:
A complete set of Token values, applied to the whole app or to one subtree.
_Avoid_: Skin, palette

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

**Key Binding**:
A mapping from a key combination to a Command, which users and Extensions can change.
_Avoid_: Shortcut, hotkey

### Packaging

**Extension**:
A package that adds Components, Behaviors, Commands, Styles or Themes to an app.
_Avoid_: Plugin, add-on, module
