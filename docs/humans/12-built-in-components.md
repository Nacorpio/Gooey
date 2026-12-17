# 12 Built-in Components and public Behaviors

`Gooey.Components` ships the Components of the Gooey Theme. Each is assembled only from public APIs (the package has no `InternalsVisibleTo`, so the compiler enforces it), which means an app or an Extension can build the same Component, or attach the same Behaviors to any Element. This guide explains the Button, the first built-in Component, and the Behaviors it is made of. The full list of Components, in three waves, is in `docs/specs/components/spec.md`.

## A Component is Parts, Behaviors and a Visual

```mermaid
flowchart TB
    subgraph Button["Button.Create(setup, ButtonProps)"]
        Ring["FocusRing (Box)<br/>Part Style: transparent, filled in FocusVisible"]
        Face["Root (Box)<br/>Part Style: fill per state and Style Variant"]
        Slot["Icon Slot (Element, optional)<br/>any Element"]
        Label["Label (Text)<br/>Part Style: text color per state"]
        Ring --> Face --> Slot
        Face --> Label
    end
    Behaviors["Behaviors on the ring:<br/>Hoverable, Pressable, Focusable"] --> Ring
    Theme["Gooey Theme Tokens"] --> Styles["Part Styles<br/>ButtonParts"]
    Styles --> Face
    Styles --> Label
    Styles --> Ring
```

The Behaviors own the interaction state and never draw. The Part Styles of `ButtonParts` say what each Part looks like in each state, as Tokens, so a Theme restyles a Button without code. The Behaviors sit on the outermost Element, so the ring and the face both take the pointer, and a press on the label bubbles up to them.

```csharp
var save = window.Mount(Button.Create, new ButtonProps("Save")
{
    Variant = ButtonVariants.Primary,              // Primary, Secondary, Ghost or Danger; a Theme can define more.
    Icon = static slot => slot.AddBox(new Rect(0f, 0f, 16f, 16f), Color.White),   // Any Element goes in the Slot.
    OnInvoke = CommandInvocation.Of<SaveDocument>(),
});
save.Position = new Point(16f, 16f);
save.IsEnabled = false;                            // A disabled Button shows its disabled Style and takes no input.
```

## One result for every way to invoke

```mermaid
flowchart LR
    Click["Pointer press and release"] --> Pressable
    Enter["Enter, when focused"] --> Pressable
    Space["Space down and up, when focused"] --> Pressable
    Code["pressable.Invoke()"] --> Pressable
    Pressable["Pressable.Invoked"] --> Command["CommandInvocation<br/>runs through the window's<br/>Command registry"]
    Command --> Handler["Command handler"]
    Palette["Key Binding, Command Palette,<br/>Agent"] --> Handler
    Pressable --> Lambda["OnInvokeAction<br/>for UI-only changes"]
```

`OnInvoke` is a `CommandInvocation`: the name of a Command and its arguments. It does not hold the handler, so the Button, a Key Binding, the Command Palette and an Agent all end in the same handler of the registry (ADR-0010). `OnInvokeAction` is a lambda for what only changes the UI, such as opening an Expander; it runs after the Command.

## The public Behaviors

| Behavior | What it does | Core pieces it uses |
| --- | --- | --- |
| `Hoverable` | Sets `Hover` while the mouse is over the Element, and raises `Entered` and `Exited` | `Behavior.OnPointerEnter` and `OnPointerExit` |
| `Pressable` | Sets `Pressed`, and raises `Invoked` for a click, Enter and Space; declares the Automation role, name and state | `InputContext.CapturePointer`, `KeyInput`, `IEnabledObserver`, `IFocusObserver` |
| `Focusable` (in `Gooey.Input`) | Sets `Focused`, `FocusVisible` and `InactiveWindow` | `IFocusObserver`, `Window.IsFocusVisible` |

They are thin: pointer capture, hover tracking, focus and the focus ring are the ones of the input pipeline (see [04 Input](04-input.md)), and a Behavior only maps them to states and one event. Each takes the `PartStyler`s of the Parts that change, because a Component has several Elements: the face fills and the label changes its text color from one hover. `AddHoverable` and `AddPressable` attach them to any Element, so a custom card gets the same keyboard activation, pointer handling and Automation role without rewriting them.

```csharp
var card = setup.AddBox(new Rect(0f, 0f, 160f, 80f), Color.White);
var styler = setup.Style(card, cardPart);

card.AddHoverable(styler);
card.AddPressable(styler).Invoked += () => Open();   // Makes the card focusable too.
card.AddBehavior(new Focusable(styler));              // Optional: the focus states.
```

### Pointer and keyboard rules

- A press of the primary button, or a touch or pen contact, takes the pointer and sets `Pressed`. The release invokes only when the pointer is still on the Element (the mouse is over it; touch and pen are within the drag threshold). Moving the mouse off while pressed clears `Pressed`, and moving back sets it again.
- Enter invokes on key down, once. Space sets `Pressed` on key down and invokes on key up. Losing focus while Space is down ends the press without invoking.
- Keys are handled only when the Element is the focused one, so a Pressable on a card does not swallow the Enter of a text box inside it.
- Touch and pen set `Pressed` and never `Hover`. A disabled Element sets neither, and `Disabled` shows instead.

## States and the focus ring

A Button styles every state per Part: hover, pressed, focus, focus-visible, disabled and inactive window. The window sets `InactiveWindow` on the focused Element only, so that is the Button it shows on.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Hover: mouse enters
    Hover --> Pressed: press
    Pressed --> Hover: release over it
    Idle --> Focused: click focuses
    Focused --> FocusVisible: a key is used
    Idle --> FocusVisible: Tab
    FocusVisible --> Focused: pointer press
    Idle --> Disabled: IsEnabled = false
```

The ring is a Box behind the face that is larger by `size.focus-ring-width`. Its Part Style fills with `color.focus-ring` in `FocusVisible` and is transparent otherwise, so a click shows no ring and Tab does, and neither runs code per frame.

## Style Variants, Density and direction

`ButtonVariants` lists `Primary`, `Secondary`, `Ghost` and `Danger`. The face and label Part Styles declare each, built from role Tokens of the Gooey Theme (`color.accent`, `color.danger-hover`, `color.transparent` and others), so a Theme restyles a Variant by setting them. The face is `size.control-height` high, never below `size.hit-target-minimum`, and its padding is `space.3`; both follow the Density, also after the Button is mounted, and a mirrored flow direction mirrors the Button with its icon first.

## Transitions and Automation, declared as data

`ButtonParts.Transitions` lists the Transitions of the Button (the face fill, the label color and the ring fill change over `motion.fast`), and `ButtonProps.Automation` and `Pressable.Automation` give its role, name and state as plain data. Neither does anything yet: Transitions take effect when the Animation milestone lands, and the Automation Tree reads the declarations when it exists (ADR-0009). The golden images do not change when Transitions start working.

## How a Component is tested

```mermaid
flowchart LR
    Grid["ButtonGrid<br/>one test definition:<br/>states x Style Variants x<br/>Theme Variants x Densities x directions"] --> Recording["Recording backend<br/>every Part's color against its Token<br/>(runs everywhere)"]
    Grid --> Golden["Golden images on WARP<br/>small tolerance (Windows)"]
    Hover["Hover one Button in a dense screen"] --> Damage["Damage covers only that Button"]
    Hover --> Alloc["0 bytes allocated per frame"]
    Scenario["Scenario --button"] --> Budget["Frame time within the Performance Budget<br/>and 0 bytes (Windows)"]
```

`ButtonGrid` is the one test definition: adding a state, a Style Variant or a Density adds its cases to both the recording-backend test and the golden images. Behaviors are tested on a bare Box through the same headless window, which also proves a third-party Component can use them.
