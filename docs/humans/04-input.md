# 04 Input

An **Input Event** is one user input that reaches an Element: a pointer move, a key press, a wheel tick, or one step of an IME composition. Gooey routes it through a fixed, inspectable path.

## The route of one Input Event

```mermaid
flowchart TD
    OS["Operating system message<br/>(WM_POINTER, WM_KEYDOWN, IME)"] --> Platform["Platform layer<br/>converts to an Input Event struct"]
    Platform --> Hit["Hit test<br/>finds the target Element<br/>(walks bounds arrays, topmost first)"]
    Hit --> Path["Build the route<br/>root ... parent ... target"]
    Path --> Intercept{"Interceptors<br/>root to target"}
    Intercept -- handled --> Done["Stop"]
    Intercept -- continue --> Behaviors{"Behaviors on the target<br/>then bubbling up to the root"}
    Behaviors -- "maps to a Command" --> Command["Command registry<br/>e.g. message.send"]
    Behaviors -- "changes interaction state" --> State["State change<br/>swaps a Style table index"]
    Command --> Handler["Command handler"]
    State --> Invalidate["Invalidate the Element<br/>(recorded as an Invalidation Cause)"]
```

- **Interceptors** see the event first, from the root down to the target. They exist so an app or Extension can change input handling without replacing a Component, for example to block typing in a read-only chat.
- **Behaviors** then handle the event on the target and bubble it up. A Behavior either changes interaction state (hovered, pressed, focused) or invokes a Command.
- **Key Bindings** map key combinations to Commands, so Behaviors and shortcuts reach the same handler.

## Pointer events and hit testing

The platform layer turns operating system pointer messages into `InputEvent` values: one `PointerInput` for each move, press, release, leave and cancel, from a mouse, a finger or a pen. On Windows the mouse goes through the same pointer messages as touch and pen, so all three take one path. A report holds the position in physical pixels from the top-left corner of the client area, the device, a pointer ID that stays the same from first contact to last, the button that changed, the buttons that are down, the modifier keys, and a `Stopwatch` timestamp.

```csharp
// An Input Event is a [Union] struct with the non-boxing pattern, so matching one allocates nothing.
if (input.TryGetValue(out PointerInput pointer) && pointer.Kind == PointerEventKind.Press)
    Console.WriteLine($"{pointer.Button} pressed at {pointer.Position}");
```

```mermaid
flowchart LR
    OS["WM_POINTERDOWN / UPDATE / UP / LEAVE"] --> Platform["Win32Window converts<br/>to a PointerInput"]
    Platform --> Window["Window.OnInput"]
    Window --> Hit["Hit test the last draw order<br/>topmost first"]
    Hit --> Target["Window.PointerTarget"]
```

Hit testing answers "which Element is drawn last at this point". The window keeps the order in which the last frame drew its Elements, so stacking order, `ZIndex` and positioning decide without a second ordering to keep in step with drawing. Walking it backwards finds the topmost Element whose rectangle contains the point. A Box with rounded corners is hit only inside its shape. Over empty window area, nothing is hit.

```csharp
var element = window.HitTest(new Point(120f, 40f));   // The Element the user sees there, or null.

glass.IsHitTestable = false;   // A shadow or a label lets input through to what is below it.
```

An Element with `IsHitTestable` set to `false` is passed over, and the Elements inside it are still hit where they are. A transparent Element that takes input is hit like any other. Because the answer comes from the last frame that was drawn, it matches what the user sees: an Element that was added since is hit from the frame that draws it, and one that was removed is not hit at once. Hit testing walks an array of integers and allocates nothing. What happens to the Element it finds is the route of the diagram above, described next.

In a test, `HeadlessWindow.SendPointer` gives the window the same reports a platform would, and `window.PointerTarget` says what the last report was over.

## Interceptors and Behaviors in code

An Input Event is for one Element, its target: the topmost Element under a pointer, or the window's `Root` where the pointer is over nothing. The route is the chain of Elements from the root to the target, and the event crosses it twice.

```csharp
// Interceptors see the event first, from the root down to the target.
panel.Intercept<PointerInput>(static (in PointerInput pointer, ref InputContext context) =>
{
    if (pointer.Button == PointerButtons.Secondary)
        context.Handle();   // Nothing after this sees the event: no later Interceptor, no Behavior.
});

// Behaviors then see it, from the target up to the root, until one handles it.
public sealed class Counts : PointerBehavior
{
    public int Presses { get; private set; }

    protected override void OnPointer(in PointerInput pointer, ref InputContext context)
    {
        if (pointer.Kind == PointerEventKind.Press)
            Presses++;
    }
}

var counts = button.AddBehavior(new Counts());
```

`InputContext` says where the event is (`Phase` is `Intercept`, `Target` or `Bubble`), its `Target`, the `Current` Element whose handler runs, and the `Environment` there. It names Elements by ID and offers no way to add or draw anything, so a Behavior can change state but not looks. An Element can have several Interceptors and Behaviors, which run in the order they were added. A Behavior belongs to one Element. Everything ends when the Element is removed, when `Dispose` is called on the Interceptor, with `RemoveBehavior`, and when the Component that attached it is unmounted.

The route is written into one buffer the window reuses, and an Element without handlers is only looked at, so dispatching allocates nothing, and does nothing at all while no Element in the window has a handler. A handler can remove Elements, including its own; the route is checked as it goes. An exception in a handler ends the dispatch and reaches the platform like any other exception on the UI thread.

## Keyboard events and focus

The platform layer turns key messages into `KeyInput` reports inside the same `InputEvent` union as the pointer, so they take the route above. A report is one of three kinds: `Down` (with `IsRepeat` set while the key is held), `Up`, and `Character`, which carries the typed text as one `Rune`, so a surrogate pair is one character and no string is made per key. A report also holds the layout-independent `Key`, the modifier keys and a `Stopwatch` timestamp. Control characters (what Enter, Tab and Escape type) are never character reports: read those keys from the down report. IME composition is not part of this; it belongs to the text editing milestone.

```csharp
field.Intercept<KeyInput>(static (in KeyInput key, ref InputContext context) =>
{
    if (key.Kind == KeyEventKind.Down && key.Key == Key.Escape)
        context.Handle();
});

public sealed class Types : KeyBehavior
{
    private readonly StringBuilder _typed = new();

    protected override void OnKey(in KeyInput key, ref InputContext context)
    {
        if (key.Kind == KeyEventKind.Character)
            _typed.Append(key.Character);   // A System.Text.Rune.
    }
}
```

`Key` names a key by what it is, not by the character the layout makes of it, and `KeyNames.GetName` gives the name a `KeyStroke` of a Key Binding uses: `Key.S` is `S`, `Key.D1` is `1`, `Key.PageDown` is `PageDown`. `key.Stroke` builds the `KeyStroke` of a report without allocating, so a Key Binding can be resolved against it. On Windows the letters and digits come from the virtual-key codes, which follow the layout, and the punctuation keys are named as on a US layout.

```mermaid
flowchart LR
    OS["WM_KEYDOWN / WM_KEYUP / WM_CHAR"] --> Platform["Win32Window converts<br/>to a KeyInput"]
    Platform --> Window["Window.OnInput"]
    Window --> Focus{"Is an Element focused?"}
    Focus -- yes --> Target["Target is the focused Element"]
    Focus -- no --> Root["Target is the root"]
    Target --> Route["Interceptors root to target,<br/>Behaviors target to root"]
    Root --> Route
```

A window has at most one focused Element, and a key goes to it and bubbles up through its ancestors; with no focus it goes to the root, where a window-level Behavior sees it. An Element opts in with `IsFocusable`. A press focuses the nearest focusable Element at or above the one that was hit, and a press anywhere else leaves the window with no focus. Focus is also lost when the Element is removed or disabled (`IsEnabled = false` on it or on an Element above it) or stops being focusable.

```csharp
button.IsFocusable = true;
button.Focus();                       // false when it is not focusable or is disabled.
var focused = window.FocusedElement;  // An Element?, null when none has focus.
window.FocusChanged += (Window _, in FocusChange change) => Log(change.Previous, change.Current);
button.Blur();                        // window.ClearFocus() clears whatever has it.
```

`FocusChanged` is a delegate with a struct argument, so raising it allocates nothing. A Behavior that implements `IFocusObserver` is told when its own Element gains or loses focus. `AddFocusable` does both steps for the usual case: it makes the Element focusable and attaches a `Focusable` Behavior that sets `InteractionState.Focused` and `InteractionState.FocusVisible` on a `PartStyler`.

The focus ring is a Part, not code. A Part Style has no outline, so the ring is a Box that sits behind the control and is larger by the ring width, and whose Part Style fills with `color.focus-ring` in the Focused state. Setting the state writes one property of one Element, as for hover, and nothing runs per frame.

```csharp
static readonly PartStyle FocusRing = PartStyle.Create("Button.FocusRing")
    .WithFill(GooeyTokens.Background)                          // Idle: blends into what is behind it.
    .WithFill(InteractionState.FocusVisible, GooeyTokens.FocusRing);

var ring = setup.AddBox(new Rect(0f, 0f, 120f + 4f, 32f + 4f), Color.Black);
var control = ring.AddBox(new Rect(2f, 2f, 120f, 32f), Color.White);   // 2 is size.focus-ring-width.
control.AddFocusable(setup.Style(ring, FocusRing));
```

In a test, `HeadlessWindow.SendKey`, `PressKey` (down then up) and `SendText` give the window the same reports a platform would.

## Moving focus: the Tab order, scopes and the focus ring

A key that no Interceptor or Behavior handled is used to move focus. Tab and Shift+Tab move along the Tab order, and the arrow keys, Home and End move inside a group. An Element that wants a key for itself, such as a text field that types tabs, handles it, and the window leaves focus alone. An app that wants another order handles the key and calls `Window.MoveFocus` or sets focus itself.

```mermaid
flowchart TD
    Key["Key down"] --> Dispatch["Dispatch to the focused Element<br/>and up through its ancestors"]
    Dispatch --> Handled{"Handled?"}
    Handled -- yes --> Done["Focus stays"]
    Handled -- no --> Which{"Which key?"}
    Which -- "Tab, Shift+Tab" --> Tab["Window.MoveFocus<br/>Next or Previous"]
    Which -- "Arrows, Home, End" --> Group["Window.MoveFocusInGroup"]
    Tab --> Reveal["Show the ring and scroll<br/>the Element into view"]
    Group --> Reveal
```

The stops of the Tab order are the focusable Elements that are enabled and shown, sorted by `FocusOrder` and then by tree order. `FocusOrder` is `0` by default, so a tree keeps its order; a negative value goes first and a positive one last. An Element that is not focusable, is disabled or lies inside a disabled Element is skipped, and so is one that a virtualized list keeps hidden. The order wraps around at both ends. Finding the next stop walks the tree twice and allocates nothing.

A focus scope is an Element with `FocusScope` set. There are two kinds.

| Kind | Tab | Arrow keys | When it ends |
|---|---|---|---|
| `Group` | The whole group is one stop. Tab enters it at the Element that had focus last, and the first one at the start. | Left and Up go to the previous Element of the group, Right and Down to the next, Home and End to the ends. They do not wrap. | Nothing happens. |
| `Trap` | Tab and Shift+Tab cycle among the Elements inside and never leave. | As in a group, when it also is inside one. | Focus returns to the Element that had it when the trap began. |

```csharp
toolbar.FocusScope = FocusScopeKind.Group;   // One Tab stop; Left and Right move between its buttons.
cut.IsFocusable = copy.IsFocusable = paste.IsFocusable = true;

dialog.FocusScope = FocusScopeKind.Trap;     // Focus moves to the first Element inside, and Tab stays there.
dialog.FocusScope = FocusScopeKind.None;     // Or dialog.Remove(): focus goes back to what had it before.
```

A trap remembers the focused Element when it begins and gives focus back when `FocusScope` is reset, or when the trap is removed with the focused Element inside it. If focus already left the trap, ending it does not pull focus back. A press with the pointer outside a trap still moves focus there, so a modal dialog also needs something that takes that press.

Focus is set from code with `Focus()`, and an Element can ask for it when it is mounted: a Component sets `FocusOnMount` in its setup, and the Element takes focus as soon as it is focusable and enabled. The request is used once.

```csharp
public static Box Dialog(ComponentSetup setup)
{
    var field = setup.AddBox(new Rect(0f, 0f, 200f, 28f), Color.White);
    field.IsFocusable = true;
    field.AcceptsText = true;
    field.FocusOnMount = true;   // Takes focus when the dialog is mounted.

    return field;
}
```

The focus ring follows how the user is working. It shows after a key was pressed, and it hides after a pointer press, because a mouse user does not need to be told what they clicked. An Element that takes text, marked with `AcceptsText`, always shows it, because the user types into it. A `Focusable` Behavior sets `InteractionState.Focused` while the Element has focus and `InteractionState.FocusVisible` with it only while the ring shows, and `Window.IsFocusVisible` tells the same. A custom Behavior implements `IFocusObserver.OnFocusVisibleChanged` to follow it.

The window tells when it is the active window. On Windows the platform window forwards `WM_ACTIVATE` and `WM_NCACTIVATE` to `IPlatformWindowEvents.OnActivationChanged`, and a headless test calls `SetActive`. Deactivating the window cancels the pointer capture, so a Behavior that began a press gets a `Cancel` report. The focused Element keeps focus. A `Focusable` sets `InteractionState.InactiveWindow` on its Styler, and clears it when the window is activated; `IFocusObserver.OnWindowActiveChanged` lets a Behavior of your own do the same. `InteractionState.Disabled` follows `IsEnabled` in the same way: `PointerStateBehavior` and `Focusable` implement `IEnabledObserver`, and disabling an Element tells those of every Element inside it.

Moving focus with `Focus()`, Tab or the arrow keys scrolls the Element into view in each scroller above it, by the least distance that shows it; an Element larger than the view is aligned at its start. `Element.ScrollIntoView()` does the same on demand.

In a test, `HeadlessWindow.SendKey`, `PressKey` and `SetActive` drive all of this without a platform.

## Why Commands sit at the end

A Command is a named intent, such as `message.send`, independent of the input that triggered it. The Enter key, a Send button, the command palette and an Agent all invoke the same Command, so a feature reachable from the keyboard is automatically reachable for Agents (ADR-0010).

```csharp
/// <summary>Sends the draft in the composer to the current conversation.</summary>
[Command("message.send", Risk = CommandRisk.Destructive)]
public sealed partial record SendMessage(string? Text = null);

// An Interceptor that blocks key presses, shortcuts included, while offline.
composer.Intercept<KeyInput>(static (in KeyInput key, ref InputContext context) =>
{
    if (key.Kind == KeyEventKind.Down && !(context.Environment.TryGet<Connection>(out var link) && link.IsOnline))
        context.Handle();
});
```

The Command declaration and the registry exist today. The source generator gives each Command record a registry entry (its name and Command Risk) and a factory that builds the record from named arguments, so a handler is bound without reflection and works under NativeAOT. The build fails when a Command has no Command Risk or when two Commands share a name.

```csharp
var registry = new CommandRegistry();
registry.Register<SendMessage>(command => chat.Send(command.Text));

// How a Key Binding, the command palette or an Agent reaches the same handler.
registry.Invoke("message.send", new(new Dictionary<string, object?> { ["Text"] = "Hello" }));
```

Each registry entry also carries what an Agent needs to call the Command as a tool: a description, taken from the record's XML summary, and a JSON schema of its parameters, with their types, defaults and the documentation of each `<param>`. Both are generated at build time, so reading them costs nothing at run time. The build also fails when a Command has no XML summary, because that summary is the tool description an Agent reads.

```csharp
foreach (var command in registry.Descriptors)
    tools.Add(new(command.Name, command.Description, command.ParameterSchema, command.Risk));
```

## Key Bindings are data

A Key Binding maps a key chord to a Command name and optional arguments. Key Bindings are loaded from JSON, so an app ships defaults and users and Extensions change them without code. A chord can have several strokes pressed one after another, such as `Ctrl+K Ctrl+S`. A binding with a `scope` applies only there and wins over a binding that applies everywhere.

```json
[
  { "key": "Enter", "command": "message.send", "scope": "composer", "allowInTextInput": true },
  { "key": "Ctrl+K Ctrl+S", "command": "file.saveAll" },
  { "key": "Ctrl+1", "command": "tab.select", "args": { "Index": 0 } }
]
```

```mermaid
flowchart LR
    Data["JSON data"] --> Load["KeyBindingSet.Load<br/>checks against the Command registry"]
    Load --> Problems["Problems<br/>malformed entry, unknown Command, conflict"]
    Load --> Table["Resolution table<br/>(scope, chord) to binding"]
    Keys["Key strokes so far"] --> Table
    Table -- "start of a longer chord" --> Wait["Wait for the next stroke"]
    Table -- "bound" --> Invoke["registry.Invoke(command, args)"]
```

Loading never throws on bad data: each problem is listed with a message that names the chord and the Command, and the rest of the set still works. Two bindings conflict when they share a scope and their chords are equal or one starts the other; the earlier one keeps the chord.

```csharp
var bindings = KeyBindingSet.Load(json, registry);

if (bindings.TryResolve(KeyChord.Parse("Enter"), "composer", out var binding))
    registry.Invoke(binding.Command, binding.Arguments);
else if (bindings.IsPrefix(strokesSoFar, "composer"))
    WaitForNextStroke();
```

### Key presses invoke Commands

A window delivers each key press to its `KeyBindings` set. The lookup sits between the Interceptors and the Behaviors, so a shortcut and a menu item reach the same handler (ADR-0010).

```mermaid
flowchart TD
    Key["Key down report"] --> Intercept{"Interceptors<br/>root to target"}
    Intercept -- handled --> Stop["Stop: the shortcut does not run"]
    Intercept -- continue --> Scoped{"Binding in a scope on the<br/>path of the focused Element?"}
    Scoped -- "match" --> Run["registry.Invoke(command, args)"]
    Scoped -- "start of a longer chord" --> Wait["Chord pending"]
    Scoped -- "no" --> Behaviors{"Behaviors<br/>target to root"}
    Behaviors -- handled --> Priority["Stop: the Behavior keeps priority"]
    Behaviors -- continue --> Global{"Binding that applies everywhere?"}
    Global -- "match" --> Run
    Global -- "start of a longer chord" --> Wait
    Global -- "no" --> Free["The key is not taken"]
```

```csharp
window.Environment.Get<CommandRegistry>().Register<SendMessage>(command => chat.Send(command.Text));
composer.AddBehavior(new KeyScopeBehavior("composer"));   // The scope of the Element and everything inside it.
composer.AddBehavior(new TextInputBehavior());            // The Element takes text.
window.KeyBindings = KeyBindingSet.Load(json, window.Environment.Get<CommandRegistry>());
```

- **Scopes.** A binding with a `scope` applies while the focused Element, or an Element above it, has a `KeyScopeBehavior` of that name. The innermost scope wins, and a scoped binding wins over a global one. A scoped binding runs before the Behaviors; a global binding runs after them, so a Behavior that handles a key keeps priority. The key is handled when a binding takes it, and the character it would type is dropped.
- **Chords.** While the strokes pressed so far are the start of a longer chord, the window waits and takes the key. `window.PendingChord` holds the strokes so far (`null` when none) and `PendingChordChanged` says when to show or hide a hint. A key that does not continue the chord cancels it and is not delivered; so does `window.KeyChordTimeout` (one second by default), measured on the Animation Clock.
- **User bindings over defaults.** An app ships default bindings and the user adds their own. `KeyBindingSet.Layer(registry, defaults, user)` makes one set in which a user binding replaces a default binding in the same scope whose chord it equals, starts or extends, without a problem. Defaults the user did not touch, and defaults in other scopes, stay. The problems of both sets are kept, so a bad user entry is still reported.

  ```csharp
  var registry = window.Environment.Get<CommandRegistry>();
  window.KeyBindings = KeyBindingSet.Layer(registry, KeyBindingSet.Load(defaultJson, registry), KeyBindingSet.Load(userJson, registry));
  ```

- **Text input.** While an Element with a `TextInputBehavior` has focus, the keys of typing (letters, digits, punctuation, Space, Enter, Backspace, Delete, arrows, without Ctrl, Alt or Meta) are not taken by a binding, unless the binding sets `"allowInTextInput": true`. Ctrl, Alt and Meta shortcuts and the function keys still run.
- **Failures.** A binding that names a Command the window's registry does not have, or a Command that throws, is reported through `window.CommandFailed` with a `CommandFailure` (the binding, `UnknownCommand` or `Failed`, and the exception). Nothing is thrown into input handling.

```csharp
window.CommandFailed += (Window _, in CommandFailure failure) => Log(failure.Binding.Command, failure.Kind);
```

Resolving a key press allocates nothing: strokes are looked up in the set as a span, and the strokes of a waiting chord live in a reused buffer. In a test, press keys with `HeadlessWindow.PressKey` and check what the Commands did.

## Allocation rules

Input Events are structs, routes are built into a reused buffer, and Behaviors run only when an event arrives. Moving the mouse over a long Chat List allocates nothing (ADR-0005). Input Events use a `[Union]` struct rather than the C# 15 `union` keyword with struct cases, because the keyword boxes each value (see `docs/research/csharp-15.md`).

## Hover and pressed state

A Component reacts to the pointer without per-frame code: a `PointerStateBehavior` sets `Hover` and `Pressed` on the `PartStyler` of a Part (see `06-styling-and-themes.md`), and the Part Style of that state is applied.

```csharp
var styler = setup.Style(box, tokens.Button);
box.AddBehavior(new PointerStateBehavior(styler));

styler.Set(InteractionState.Disabled, true);   // Shows the disabled Style, and the Element ignores the pointer.
```

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Hover: mouse enters
    Hover --> Idle: mouse leaves
    Hover --> Pressed: press, pointer captured
    Idle --> Pressed: touch or pen press
    Pressed --> Idle: last button released, or Cancel
```

- **Enter and exit.** The window remembers the Elements the mouse is over, from the root to the deepest one. When a report changes them, it calls `OnPointerExit` on the Behaviors of each Element that was left, deepest first, then `OnPointerEnter` on those that were entered. An Element is entered once while the pointer moves between its descendants, so a button is hovered while the pointer is over its label. The two calls are virtual methods of `Behavior`, so any Behavior can follow hover, and they run no Interceptors and do not bubble. Only the mouse hovers; touch and pen set Pressed only.
- **Capture.** A press makes the Behavior call `context.CapturePointer()`. Until the last button is released, every report of that pointer goes to that Element wherever the pointer is, so the press ends on it. While away, the Element is not hovered. The first Element to capture keeps the pointer; an Element that presses inside another one still sees the release, because the release bubbles.
- **Capture lost.** When the system cancels input, or the platform calls `Window.CancelPointerCapture()` as the window is deactivated, the Element gets a `PointerEventKind.Cancel` report and its Behavior clears Pressed. The report goes along the route of other pointer reports, so it bubbles to the ancestors of the holder, and an ancestor that follows a drag a descendant started ends it too. `Window.CapturedElement` names the holder.
- **Disabled.** While the Styler has `InteractionState.Disabled`, the Behavior sets neither state and does not capture.
- **Invalidation.** A change of state records an `InvalidationReason.InteractionStateChanged` cause that names the Element, and only when the state changed, so moving within an Element records nothing. Tracking hover allocates nothing, also over 5,000 Elements.

## Clicks, drags and the cursor

A `GestureBehavior` turns the pointer reports of its Element into gestures, so no Behavior repeats thresholds and timing. It is built on the same pipeline as `PointerStateBehavior`: it captures the pointer on a press, follows one pointer at a time, and lets the event continue to the ancestors.

```csharp
var gestures = box.AddBehavior(new GestureBehavior());
gestures.Clicked += (in GestureInput gesture) => Open();
gestures.DoubleClicked += (in GestureInput gesture) => Rename();
gestures.SecondaryClicked += (in GestureInput gesture) => ShowMenu(gesture.Position);   // Right button, or a long press of touch or pen.
gestures.DragMoved += (in GestureInput gesture) => offset += gesture.Delta.X;
gestures.DragCanceled += (in GestureInput gesture) => offset = start;                    // Escape, or the pointer was lost.
```

```mermaid
stateDiagram-v2
    [*] --> Pending: press
    Pending --> Click: release, moved less than the drag threshold
    Pending --> Dragging: moved past the drag threshold
    Pending --> LongPress: touch or pen held still
    Dragging --> [*]: release (DragEnded)
    Dragging --> [*]: Escape or Cancel (DragCanceled)
    Click --> [*]: second click in time and distance also raises DoubleClicked
```

- **Click and double click.** A click is a press and release with movement under the drag threshold. A second click whose press is within the double click time and distance of the first press also raises `DoubleClicked`; the click after it starts a new series.
- **Drag.** Moving past the threshold raises `DragStarted`, then `DragMoved` for each move and `DragEnded` on release. A drag carries no data yet. Pressing Escape, or the platform calling `Window.CancelPointerCapture()`, sends a `Cancel` report and raises `DragCanceled`.
- **Touch and pen.** They follow the same gestures. A press that stays still for the long press time raises `SecondaryClicked`, timed by a Wake-up of the window's Animation Clock, so nothing runs per frame.
- **Thresholds.** The platform provides an `IGestureSettings` (`Win32Platform` reads `GetDoubleClickTime`, `SM_CXDOUBLECLK` and `SM_CXDRAG`; `HeadlessPlatform` uses `GestureSettings.Default`). The window puts it in the Environment together with the platform's `TimeProvider`, so an app replaces it for the window or for one subtree, or sets `GestureBehavior.Settings` for one Element. A test gives `HeadlessPlatform` a `ManualTimeProvider` and advances it.

```csharp
var options = new WindowOptions("App", new PixelSize(800, 600))
{
    Environment = EnvironmentValues.Empty.With<IGestureSettings>(new GestureSettings { DragThreshold = 8f }),
};
```

**Cursor shape.** `element.Cursor = CursorShape.Hand` attaches a `CursorBehavior`. The window recomputes the cursor only when the Elements under the mouse change, taking the first `ICursorSource` Behavior from the innermost Element outward, and calls `IPlatformWindow.SetCursor` only when the shape differs, so a cursor costs nothing per frame. An app implements `ICursorSource` to choose the shape from its own state.

Recognizing gestures allocates nothing: the reports are structs and the handlers are delegates that are subscribed once.

## Clipping, scrolling and the wheel

Input lands on what the user sees. Hit testing walks the Elements the last frame drew, and for each one it remembers the clip the Element was drawn within, so a point is tested against the Element and against the clip together. The part of an Element outside the clip of an ancestor (`Overflow.Clip` or `Overflow.Scroll`, rounded corners included) takes no input, and the Element below it gets the point instead. A scrolled Element sits where the frame drew it, so scrolling moves what is hit with the frame that draws it. A virtualized list draws only the items it has built, so only those can be hit.

```mermaid
flowchart TD
    Point["Point"] --> Walk["Walk the draw order, topmost first"]
    Walk --> Rect["Inside the Element's rectangle<br/>and rounded corners?"]
    Rect -- "no" --> Walk
    Rect -- "yes" --> Clip["Inside the clip it was drawn within?<br/>(clip rectangle and rounded corners)"]
    Clip -- "no" --> Walk
    Clip -- "yes" --> Hit["Hit"]
```

The wheel and a touch pan are one more Input Event case, `WheelInput`: a position, a distance in physical pixels along and down (positive scrolls toward the end of the content), the device, whether the distances are exact pixels, the modifier keys and a timestamp. The platform converts notches to pixels before it reports them, so an Element scrolls by what it is given. The event goes to the topmost Element under the pointer, or to the root over empty area, and takes the usual route.

Scrolling is a built-in Behavior, `WheelScrollBehavior`. Setting `Overflow.Scroll` on an Element attaches one, and leaving `Overflow.Scroll` detaches it. It runs on the way up from the target, so the nearest scrolling ancestor goes first. If it can move along an axis the event asks for, it scrolls as far as the content allows and handles the event. At the end of its range it lets the event bubble, and the next scrolling ancestor scrolls. This is scroll chaining.

```mermaid
sequenceDiagram
    participant W as Wheel
    participant R as Row (target)
    participant I as Inner list (scroll)
    participant O as Outer page (scroll)
    W->>R: WheelInput
    R->>I: bubbles
    I-->>I: scrolls, handles the event
    W->>R: WheelInput (inner at its end)
    R->>I: bubbles
    I->>O: nothing to scroll, bubbles
    O-->>O: scrolls, handles the event
```

An app changes this the way it changes any interaction. It can intercept `WheelInput` and handle it, or replace the Behavior:

```csharp
var list = window.AddBox(new Rect(0f, 0f, 200f, 300f), Color.White);
list.Overflow = Overflow.Scroll;                       // Attaches a WheelScrollBehavior.

// Stop the wheel for the whole window.
window.Root.Intercept<WheelInput>(static (in WheelInput wheel, ref InputContext context) => context.Handle());

// Or scroll in a way of your own.
list.RemoveBehavior(list.FindBehavior<WheelScrollBehavior>()!);
list.AddBehavior(new MyScrolling());
```

Shift turns a vertical distance into a horizontal one, and Ctrl leaves the event to other Behaviors, which can zoom. Tests send wheel events with `SendWheel` on `HeadlessWindow` and `HeadlessPlatform`. Scrolling a virtualized list of 100,000 items by wheel allocates nothing per frame.

## How CI holds the input budgets

The allocation rules above are gates, not intentions. The `performance` job of CI runs three checks (ADR-0012):

- **Hit-test and dispatch benchmarks.** `HitTestBenchmarks.HitTest` tests 64 points in a tree of 5,000 nested, clipped Elements, and `DispatchBenchmarks.Move` sends 64 pointer moves through Interceptors and Behaviors on that tree. Both must allocate 0 bytes, like every layout benchmark, and are judged for time against `eng/performance-baselines.json` and against the base commit.
- **The Chat List scroll Scenario.** `Gooey.Scenarios.exe --chat-scroll` scrolls a virtualized list of 100,000 messages by wheel and by pointer movement. It fails when any step allocates a byte on the UI thread or the render thread.
- **Idle input.** The same Scenario runs steps without any input. It fails when one presents a frame or allocates.

```mermaid
flowchart LR
    Warm["Warm-up steps<br/>build rows, grow buffers"] --> Wheel["Wheel down and up<br/>every step presents a frame"]
    Wheel --> Move["Pointer sweep<br/>hover changes present frames"]
    Move --> Idle["Idle steps<br/>no frame, no bytes"]
    Wheel --> Gate{"0 bytes<br/>in every step?"}
    Move --> Gate
    Idle --> Gate
    Gate -- no --> Fail["Exit code 1, CI fails"]
```
