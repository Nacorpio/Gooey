# 12 Built-in Components and public Behaviors

`Gooey.Components` ships the Components of the Gooey Theme. Each is assembled only from public APIs (the package has no `InternalsVisibleTo`, so the compiler enforces it), which means an app or an Extension can build the same Component, or attach the same Behaviors to any Element. This guide explains the Button, the first built-in Component, the Behaviors it is made of, and the Components built on it and on them: Icon, Icon Button, Toggle Button, Checkbox and Switch. The full list of Components, in three waves, is in `docs/specs/components/spec.md`.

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
| `Toggleable` | Switches a Boolean `Signal` when its `Pressable` is invoked, shows the value as a Style Variant, and declares the checked and mixed states | `Pressable.Invoked`, `Signal<T>`, `PartStyler.Variant` |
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

## Icons

An Icon is a glyph of an icon font, drawn through the same Glyph Atlas as text. It is as crisp as a letter at every size and Density, needs no vector renderer, and costs one glyph in the draw list. The default set is [Lucide](https://lucide.dev) (ISC license), which ships with the package together with its license.

```mermaid
flowchart LR
    Name["IconProps(name)<br/>such as 'check'"] --> Set["IIconSet<br/>(Environment, default: LucideIconSet)"]
    Set --> Glyph["one character<br/>of the icon font"]
    Token["Token font.icon<br/>(a Theme can replace it)"] --> Text["Text Element<br/>in the icon font"]
    Glyph --> Text
    Text --> Atlas["Glyph Atlas<br/>(same as text)"]
    Content["IconProps.Content<br/>any Element"] -. "instead of the glyph" .-> Slot["Slot of the Icon"]
    Text --> Slot
```

```csharp
var check = window.Mount(Icon.Create, new IconProps("check") { Variant = IconVariants.Success, Size = 20f });
var photo = window.Mount(Icon.Create, IconProps.FromContent(static slot => slot.AddBox(new Rect(0f, 0f, 16f, 16f), Color.White)));
```

- **The font is a Token.** `font.icon` holds the font of the icon set, so a Theme changes the icons by setting it. The names are looked up in the `IIconSet` of the Environment, which is `LucideIconSet` unless an app provides another (`environment.With<IIconSet>(mySet)`), so a Theme that swaps the font can also swap what the names mean.
- **The font is found without installing it.** The package copies `Fonts/lucide.ttf` beside the app. `Icon` calls `LucideFont.Register()`, which records the file in `FontFiles`, the registry of font files that a font system consults for a family the operating system lacks. An installed family of the same name always wins.
- **The Slot takes any Element.** `IconProps.Content` replaces the glyph, so an Image, or a vector icon once `Gooey.Vector` exists, sits where the glyph would. The Slot is as large as `IconProps.Size`, which defaults to `size.icon`.
- **Color follows a Style Variant.** `IconVariants` lists `Muted`, `Accent`, `Danger`, `Success` and `Warning`, which read the `color.*-text` Tokens. An Icon with no Variant is drawn in the text color.
- **An Icon is decorative unless it has a `Label`,** which makes it an image with that name in its declared Automation. Beside text that says the same, leave it out.

## Icon Button

An Icon Button is a Button with no label. `IconButton.Create` mounts `Button.Create` with `ButtonProps.IconName`, so it has the same Parts, Style Variants (Ghost by default), Behaviors, states and Density, and its glyph follows every one of them: a primary Icon Button draws its icon in the color of text on the accent, and a disabled one in the disabled text color. Its face is a square as high as a Button, never below `size.hit-target-minimum`.

```csharp
var copy = window.Mount(IconButton.Create, new IconButtonProps("copy", "Copy code")
{
    OnInvoke = CommandInvocation.Of<SaveDocument>(),
});
```

The accessible name is the second positional argument of `IconButtonProps`, and an empty one throws when the Icon Button is mounted, because an icon alone tells a screen reader and an Agent nothing. `IconButtonProps.Automation` declares the role, that name and the state as data.

## Toggles: Toggleable, Toggle Button, Checkbox and Switch

`Toggleable` is a public Behavior bound to a Boolean `Signal`. It sits on top of a `Pressable`, so a click, Space and `Toggleable.Toggle()` all end in the same flip of the Signal and the same `Toggled` event. The Signal is the source of truth: writing it from elsewhere changes how the Element looks too, and raises no event.

```mermaid
flowchart LR
    Click["Pointer press and release"] --> Pressable
    Space["Space down and up"] --> Pressable
    Enter["Enter (Toggle Button only)"] --> Pressable
    Code["toggleable.Toggle()"] --> Pressable
    Pressable["Pressable.Invoked"] --> Toggleable["Toggleable<br/>flips the Signal<br/>(mixed becomes checked)"]
    Toggleable --> Signal["Signal&lt;bool&gt; IsChecked"]
    Signal --> Variant["Style Variant of each Part:<br/>default, checked or mixed"]
    Toggleable --> Event["Toggled(bool)"] --> Command["OnToggle Command,<br/>then OnToggleAction"]
```

```csharp
var isOn = new Signal<bool>(false);
var box = setup.AddBox(new Rect(0f, 0f, 24f, 24f), Color.White);
var toggleable = box.AddToggleable(isOn, setup.Style(box, cardPart));

toggleable.Toggled += on => Console.WriteLine(on);
```

The value shows as a Style Variant, not as an Interaction State. A Part Style declares the looks for `ToggleVariants.Checked` and `ToggleVariants.Mixed`, and the unchecked look is its default one, so a hover over a checked box and a hover over an unchecked one are styled by the same state machine and a Theme restyles both with Tokens. Choosing a Variant takes a table the Theme already built, so toggling allocates nothing.

| Component | Role it declares | Toggled by | Looks |
| --- | --- | --- | --- |
| `ToggleButton` | `ToggleButton` | pointer, Space, Enter | A `Button` in the Variant of its props while off, and primary while on. It is built from `Button.Build`, so it has every Part and state of a Button |
| `Checkbox` | `Checkbox` | pointer on the box or the label, Space | A 16 px box with a border, a face and a check mark (or a dash when mixed) drawn from the icon font. Optional `IsMixed` Signal |
| `Switch` | `Switch` | pointer on the track or the label, Space | A track and a thumb, which sits at the start of the track while off and at the end while on, so a mirrored flow direction mirrors it with no code |

Enter toggles a Toggle Button, as it invokes a Button, and does nothing on a Checkbox or a Switch, as on native ones, so it reaches a default button or a form (`Pressable.InvokesOnEnter`). A Checkbox is mixed while its `IsMixed` Signal is `true`, which shows a dash and declares `AutomationStates.Mixed`; toggling it clears the flag and checks the Checkbox. Each runs its `OnToggle` Command through the Command registry of the window and then its `OnToggleAction`, which gets the new value. A Checkbox and a Switch put their Behaviors on the whole row, so the label is part of the hit target, and the row is never lower than `size.hit-target-minimum`.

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

`ButtonParts.Transitions` lists the Transitions of the Button (the face fill, the label color and the ring fill change over `motion.fast`), and `ButtonProps.Automation` and `Pressable.Automation` give its role, name and state as plain data. The other Components do the same: `CheckboxParts.Transitions` and `SwitchParts.Transitions` (which also slides the thumb over `motion.normal`), and `IconButtonProps.Automation`, `ToggleButtonProps.Automation`, `CheckboxProps.Automation`, `SwitchProps.Automation` and `Toggleable.Automation`, which add `Checked` and `Mixed` to the states. Neither does anything yet: Transitions take effect when the Animation milestone lands, and the Automation Tree reads the declarations when it exists (ADR-0009). The golden images do not change when Transitions start working.

## How a Component is tested

```mermaid
flowchart LR
    Grid["ButtonGrid<br/>one test definition:<br/>states x Style Variants x<br/>Theme Variants x Densities x directions"] --> Recording["Recording backend<br/>every Part's color against its Token<br/>(runs everywhere)"]
    Grid --> Golden["Golden images on WARP<br/>small tolerance (Windows)"]
    Hover["Hover one Button in a dense screen"] --> Damage["Damage covers only that Button"]
    Hover --> Alloc["0 bytes allocated per frame"]
    Scenario["Scenario --button"] --> Budget["Frame time within the Performance Budget<br/>and 0 bytes (Windows)"]
```

`ButtonGrid` is the one test definition of the Button: adding a state, a Style Variant or a Density adds its cases to both the recording-backend test and the golden images. The Icon Button, Toggle Button, Checkbox and Switch share `ComponentSheet`, which a Component subclasses by saying how one cell is mounted and which Parts a cell draws, so one definition generates every sheet (rows of looks by the seven states, in each Theme Variant, Density and direction) for both kinds of test. Behaviors are tested on a bare Box through the same headless window, which also proves a third-party Component can use them. The dense Scenarios `--icon-button` (1,080 Icon Buttons, hovered one after the other) and `--toggle` (1,080 Checkboxes, Switches and Toggle Buttons, clicked one after the other) run in the same way as `--button`.
