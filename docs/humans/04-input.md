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

An Element with `IsHitTestable` set to `false` is passed over, and the Elements inside it are still hit where they are. A transparent Element that takes input is hit like any other. Because the answer comes from the last frame that was drawn, it matches what the user sees: an Element that was added since is hit from the frame that draws it, and one that was removed is not hit at once. Hit testing walks an array of integers and allocates nothing; Behaviors and Interceptors (the route of the diagram above) come next and are not built yet.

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
    protected override void OnKey(in KeyInput key, ref InputContext context)
    {
        if (key.Kind == KeyEventKind.Character)
            Append(key.Character);   // A System.Text.Rune.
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

`FocusChanged` is a delegate with a struct argument, so raising it allocates nothing. A Behavior that implements `IFocusObserver` is told when its own Element gains or loses focus. `AddFocusable` does both steps for the usual case: it makes the Element focusable and attaches a `Focusable` Behavior that sets `InteractionState.Focused` on a `PartStyler`.

The focus ring is a Part, not code. A Part Style has no outline, so the ring is a Box that sits behind the control and is larger by the ring width, and whose Part Style fills with `color.focus-ring` in the Focused state. Setting the state writes one property of one Element, as for hover, and nothing runs per frame.

```csharp
static readonly PartStyle FocusRing = PartStyle.Create("Button.FocusRing")
    .WithFill(GooeyTokens.Background)                          // Idle: blends into what is behind it.
    .WithFill(InteractionState.Focused, GooeyTokens.FocusRing);

var ring = setup.AddBox(new Rect(0f, 0f, 120f + 4f, 32f + 4f), Color.Black);
var control = ring.AddBox(new Rect(2f, 2f, 120f, 32f), Color.White);   // 2 is size.focus-ring-width.
control.AddFocusable(setup.Style(ring, FocusRing));
```

In a test, `HeadlessWindow.SendKey`, `PressKey` (down then up) and `SendText` give the window the same reports a platform would.

## Why Commands sit at the end

A Command is a named intent, such as `message.send`, independent of the input that triggered it. The Enter key, a Send button, the command palette and an Agent all invoke the same Command, so a feature reachable from the keyboard is automatically reachable for Agents (ADR-0010).

```csharp
/// <summary>Sends the draft in the composer to the current conversation.</summary>
[Command("message.send", Risk = CommandRisk.Destructive)]
public sealed partial record SendMessage(string? Text = null);

// An Interceptor that blocks presses while offline. Only pointer reports exist so far; key presses arrive with the keyboard.
composer.Intercept<PointerInput>(static (in PointerInput pointer, ref InputContext context) =>
{
    if (pointer.Kind == PointerEventKind.Press && !(context.Environment.TryGet<Connection>(out var link) && link.IsOnline))
        context.Handle();
});
```

The Command declaration and the registry exist today. The source generator gives each Command record a registry entry (its name and Command Risk) and a factory that builds the record from named arguments, so a handler is bound without reflection and works under NativeAOT. The build fails when a Command has no Command Risk or when two Commands share a name.

```csharp
var registry = new CommandRegistry();
registry.Register<SendMessage>(command => composer.Send(command.Text));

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
  { "key": "Enter", "command": "message.send", "scope": "composer" },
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

Delivering key presses to Key Bindings is part of the input milestone; today the set covers the data and its resolution.

## Allocation rules

Input Events are structs, routes are built into a reused buffer, and Behaviors run only when an event arrives. Moving the mouse over a long Chat List allocates nothing (ADR-0005). Input Events use a `[Union]` struct rather than the C# 15 `union` keyword with struct cases, because the keyword boxes each value (see `docs/research/csharp-15.md`).
