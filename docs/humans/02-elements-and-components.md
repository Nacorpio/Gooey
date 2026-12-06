# 02 Elements and Components

## The vocabulary

```mermaid
classDiagram
    direction LR
    class Component {
        name, e.g. Button
        default Behaviors
        default Visual
        Parts and Slots
    }
    class Element {
        ID (integer)
        position and size
        interaction state
    }
    class Behavior {
        handles Input Events
        owns interaction state
        emits automation semantics
        never draws
    }
    class Visual {
        draws per interaction state
        never handles input
    }
    Component "1" --> "many" Element : creates
    Element "1" --> "0..*" Behavior : runs
    Element "1" --> "1" Visual : drawn by
```

- An **Element** is one unit of UI in the tree.
- A **Component** is a named, reusable kind of Element, such as Button or Chat List. It pairs default Behaviors with a default Visual.
- A **Behavior** is interaction logic. A Button's press Behavior turns pointer and key input into a "pressed" state and an invoke Command.
- A **Visual** is appearance. A Button's Visual says how its Parts look when idle, hovered, pressed, focused or disabled.

Behaviors, Visuals, Parts and Slots are not built yet: today a Component is the function described below.

Because Behaviors and Visuals never overlap, you can restyle a Button completely and it is still announced as a button by screen readers and still works for Agents (ADR-0004).

## The Element tree, today

A window holds a tree of Elements. The primitives are Box, Text, Image (below) and Group, which draws nothing and only holds other Elements, and any of them can hold children (`docs/specs/core-framework/issues/15-nest-elements-and-remove-them.md`).

```csharp
var card = window.AddBox(new Rect(8f, 8f, 200f, 80f), Color.White, cornerRadius: 8f);
card.AddText(new Point(8f, 8f), "Hello", new Font("Segoe UI", 16f), Color.Black); // (16, 16) within the window

Element element = card; // a handle to any kind of Element
element.MoveToEnd();    // draws the card and the Text over the siblings of the card
element.Remove();       // removes the card and the Text in it

Element toolbar = window.AddGroup();
Element first = toolbar.AddGroup();
Element second = toolbar.AddGroup();
second.MoveBefore(first); // reorders siblings, with their subtrees
second.MoveToEnd();
```

- A Text draws characters its font lacks, such as Chinese characters and symbols, from fallback fonts (see `03-rendering.md`).
- Elements draw in tree order: a parent before its children, and earlier siblings before later ones.
- An Element is placed from the top-left corner of its parent (see below).
- Removing an Element removes its whole subtree. Using a handle to a removed Element throws `InvalidOperationException`, even after a new Element reuses its storage.
- Any number of additions, moves and removals before a frame present one frame. A move changes the order only among siblings, and runs no Component again.

The store keeps the tree as index columns (parent, first child, siblings), and puts the index of a removed Element on a free list for the next one.

## Positions

An Element's position is measured from the top-left corner of its parent, and a child of the window is placed from the client area. So moving a parent moves everything inside it (`docs/specs/core-framework/issues/24-position-elements-relative-to-their-parent.md`).

```mermaid
flowchart TD
    W["Window<br/>client area"] --> C["card, a Box<br/>position (100, 40)<br/>within the window (100, 40)"]
    C --> G["toolbar, a Group<br/>position (8, 8)<br/>within the window (108, 48)"]
    G --> B["button, a Box<br/>position (32, 0)<br/>within the window (140, 48)"]
```

```csharp
var card = window.AddBox(new Rect(100f, 40f, 240f, 120f), Color.White);
var toolbar = card.AddGroup();            // At the corner of the card.
toolbar.Position = new Point(8f, 8f);
var button = toolbar.AddBox(new Rect(32f, 0f, 24f, 24f), Color.Black);

Point before = button.WindowPosition;     // (140, 48)
card.Bounds = card.Bounds with { X = 300f };
Point after = button.WindowPosition;      // (340, 48)
Rect local = button.Bounds;               // Still at (32, 0) of the toolbar.
```

- A Box and an Image have their position in `Bounds`, a Text in `Origin`, and every Element handle, a Group too, has `Position`. A new Group is at (0, 0) of its parent.
- `WindowPosition` is where the top-left corner of an Element is within the window. It is correct as soon as something changes, before a frame draws it, and reading it allocates nothing: it adds up the positions of the Element and its ancestors.
- Moving a parent runs no Component again and shapes no Text again. The next frame redraws where the moved Elements were and where they are now (see `03-rendering.md`). Resizing a parent moves nothing inside it.
- A parent does not clip: a child with a negative position, or one beyond the size of its parent, is drawn all the same.
- Positions are in physical pixels, x growing to the right and y downwards. A parent with a Layout places its children instead (see below).

## Layout

A **Layout** places the children of a window or an Element. Without one, children stay where they are put. `StackLayout` places children one after another along one axis, and `FlexLayout` is CSS flexbox (see below). Wrapping text, positioning, scrolling and the virtualized list build on the same protocol in later tickets (ADR-0028).

```csharp
window.Layout = new StackLayout();                          // The window's size reaches it, also after a resize.
var header = window.AddBox(new Rect(0f, 0f, 0f, 48f), Color.Black); // No width of its own: as wide as the window.

var toolbar = window.AddGroup();                            // As high as what it holds.
toolbar.Layout = new StackLayout { Axis = LayoutAxis.Horizontal, Gap = 8f, Alignment = LayoutAlignment.Center };
toolbar.AddBox(new Rect(0f, 0f, 24f, 24f), Color.Black);
var title = toolbar.AddText(default, "Inbox", new Font("Segoe UI", 16f), Color.Black);

Rect placed = title.Bounds;                                 // Laid out as soon as it is read.
```

A Layout answers two questions. How large does the Element want to be, within these constraints? And where, in the size it got, does each child go?

```mermaid
sequenceDiagram
    participant W as Window (frame)
    participant L as Layout of an Element
    participant C as Children
    W->>L: Measure(children, constraints)
    L->>C: child.Measure(constraints)
    C-->>L: size it wants
    L-->>W: size the Element wants
    W->>L: Arrange(children, size)
    L->>C: child.Arrange(rectangle from top and start)
```

An Element decides its size like this, on each axis separately.

| The child | Its size |
| --- | --- |
| Was given a width or height above `0` | That, brought within the constraints |
| Is a Text | The shaped line, rounded up to whole pixels |
| Has a Layout | What the Layout measures |
| Is an Image | The size of its Picture |
| Anything else | Nothing, unless the constraints ask for more |

- A parent's Layout ignores the position a child was given. `Bounds`, `Position` and `Origin` still return what the app set, and removing the Layout puts the children back there. `LayoutBounds`, `WindowPosition` and `Text.Bounds` say where an Element is.
- A Group in a Layout takes room only if it has a Layout of its own. Give the Group that `MountEach` returns one to stack its rows.
- Directions are logical: a Layout places a child from its **start**. Start is the left edge, or the right edge in a subtree with a Flow Direction of `Rtl` (see below).
- A child may carry values for the Layout of its parent, such as how many columns it spans (see `09-extending-gooey.md`).
- Layout runs once before a frame, and only for what a change affects.

```mermaid
flowchart TD
    Change["A child is added, removed, moved or resized,<br/>or a line or Picture changes size"] --> Parent["Invalidate the parent's Layout"]
    Parent --> Fixed{"Can its size depend<br/>on its content?"}
    Fixed -- "yes: no size of its own" --> Up["Invalidate its parent too"]
    Up --> Fixed
    Fixed -- "no: window, Text, both sizes given,<br/>or no Layout above" --> Pass["The next pass starts here"]
    Pass --> Skip["Subtrees with unchanged size and content<br/>are not measured or arranged again"]
```

- Each Invalidation Cause says why Layout ran: `LayoutChanged`, `LayoutChildrenChanged` or `LayoutSizeChanged`, with the Element.
- Changing a color lays out nothing. Layout that ends in the same places adds no Damage. A steady frame with Layout allocates 0 bytes.

### Flexbox

`FlexLayout` lays children out as CSS flexbox does, written with start and end. Its rectangles are those of a browser for the same input: the tests hold it to what Chromium gives, including a shrinking item that meets its smallest size.

```csharp
// A chat: the message list takes the room the composer leaves; in the composer the field grows and the button does not.
window.Layout = new FlexLayout { Direction = FlexDirection.Column };

var messages = window.AddGroup();
Element list = messages;
list.SetLayoutValue(FlexLayout.Grow, 1f);
list.SetLayoutValue(FlexLayout.MinHeight, 0f);       // Like min-height: 0 in CSS.

var composer = window.AddBox(new Rect(0f, 0f, 0f, 48f), Color.White);
composer.Layout = new FlexLayout { Gap = 8f, Padding = new LayoutThickness(8f), AlignItems = LayoutAlignment.Center };
var field = composer.AddBox(new Rect(0f, 0f, 0f, 32f), Color.Black);
((Element)field).SetLayoutValue(FlexLayout.Grow, 1f);
composer.AddBox(new Rect(0f, 0f, 32f, 32f), Color.Black);
```

| CSS | Gooey |
| --- | --- |
| `flex-direction`, `flex-wrap` | `FlexLayout.Direction` (`Row`, `Column`), `Wrap` (`NoWrap`, `Wrap`, `WrapReverse`) |
| `gap`, `column-gap`, `row-gap` | `Gap` sets `ItemGap` (between items) and `LineGap` (between lines) |
| `padding` | `Padding`, a `LayoutThickness` of `Start`, `Top`, `End`, `Bottom` |
| `align-items`, `justify-content`, `align-content` | `AlignItems`, `JustifyContent`, `AlignContent` |
| `flex-grow`, `flex-shrink`, `flex-basis` | The layout values `Grow`, `Shrink`, `Basis` of a child |
| `margin`, `align-self` | The layout values `Margin`, `AlignSelf` |
| `min-width`, `max-width`, `min-height`, `max-height` | The layout values `MinWidth`, `MaxWidth`, `MinHeight`, `MaxHeight` |

A `Row` runs along the flow of a line, from start to end, and a `Column` from the top down. Across a `Row` the start is the top. With `WrapReverse` the start across the axis is the bottom, as in CSS.

```mermaid
flowchart LR
    Base["Base size of each item<br/>basis, else given size, else what it wants"] --> Hyp["Clamp to min and max"]
    Hyp --> Lines["Break into lines<br/>when the Layout wraps"]
    Lines --> Share["Share the free room by grow,<br/>or the missing room by shrink and base size"]
    Share --> Freeze["Items that hit a limit keep it,<br/>the rest share what is left"]
    Freeze --> Cross["Size lines and items across the axis"]
    Cross --> Place["Justify along, align across"]
```

- A size of `0` means none, as `auto` does: the item takes what it wants. A `Basis` of `0f` is how to say a basis of zero.
- Where an item has no smallest size, it cannot shrink below what it holds, or below its given size if that is smaller, as in CSS. Set `MinWidth` or `MinHeight` to `0f` to let it. Where an item holds a layout that can shrink, "what it holds" is what the layout wants with no limit, which can be more than a browser's minimum content.
- Auto margins and baseline alignment are not supported. Fractions of a pixel are kept as CSS keeps them.
- `FlexLayout` is written on the public protocol alone, with `LayoutChild.MeasureContent` for what an item holds apart from its given size. A layout of your own can do the same.
- A layout of a dense window of nested flex Elements allocates 0 bytes once warm.

### Flow direction

`FlowDirection` decides where the start is. `Ltr` starts at the left edge and `Rtl` at the right. It is set on the window or on any Element, applies to everything below it, and a descendant can set another. `Inherit` is the default.

```csharp
window.Layout = new FlexLayout { Gap = 8f, Padding = new LayoutThickness(16f, 0f, 0f, 0f) };
window.FlowDirection = FlowDirection.Rtl;   // The same code now serves Arabic and Hebrew.

sidebar.FlowDirection = FlowDirection.Ltr;  // A subtree can keep the other direction.
```

```mermaid
flowchart LR
    Layout["Layout.Arrange<br/>rectangle from the start"] --> Store["ElementStore.Arrange<br/>the one place start becomes a side"]
    Store -- "parent flows Ltr" --> L["x = start"]
    Store -- "parent flows Rtl" --> R["x = parent width - start - width"]
```

- Only where children are placed is mirrored. Sizes, and what a Layout measures, stay the same, so changing the direction measures nothing again, and presents one frame.
- Padding and margins are logical too: `Padding.Start` is at the right edge in a right-to-left subtree. No public member of the layout API says left or right.
- Mirroring is done per parent, relative to it: a child's own children are mirrored by the child's direction.

## Images

An **Image** draws one **Picture**, scaled to its rectangle, with rounded corners. A Picture holds pixels: the app gives them, or the platform decodes them from an encoded file such as a PNG or a JPEG.

```csharp
// From pixels, in rows from the top, with straight alpha.
var picture = new Picture(new PixelSize(64, 64), pixels);
window.AddImage(new Rect(8f, 8f, 64f, 64f), picture, cornerRadius: 8f);

// From a file, decoded by the platform's IPictureDecoder, which on Windows is the Windows Imaging Component.
static Element Avatar(ComponentSetup setup, string path)
{
    var picture = setup.Environment.Get<IPictureDecoder>().DecodeFile(path);

    return setup.AddImage(new Rect(8f, 8f, 40f, 40f), picture, cornerRadius: 20f);
}

picture.SetPixels(nextFrame); // Redraws every Image of the picture, in every window.
```

```mermaid
flowchart LR
    File["Encoded file<br/>PNG, JPEG, ..."] -- "IPictureDecoder" --> Picture
    Pixels["Pixels of the app"] --> Picture
    Picture --> A["Image"]
    Picture --> B["Image"]
    A & B --> Texture["One texture per window,<br/>released with the last Image"]
```

- Create a Picture once and share it. Every Image of the same Picture object in a window uses one texture. Decoding the same file twice gives two Pictures and two textures.
- A window releases the GPU memory when its last Image of the Picture is removed or shows another. The Picture keeps its pixels in memory until nothing refers to it.
- `SetPixels` may be called from any thread, for example by a video decoder. It copies the pixels, so the caller can reuse its array, and it allocates nothing once the Picture has been replaced a few times. The size of a Picture never changes.
- `Image.Picture`, `Image.Bounds` and `Image.CornerRadius` can be set and bound to Signals like the properties of a Box.
- Decoding a large file takes time, so decode it away from the UI thread. The decoder works on any thread.
- A decoder reports bytes it cannot read with `InvalidDataException`. A file with several frames gives its first. Color profiles and orientation tags are not applied.

## Writing a Component

A Component is a function that takes a setup and a props record, runs once, builds Elements and returns the one it added (ADR-0018). It does not run again when state changes. A static method is a Component, and so is a method of a record.

```csharp
public sealed record MessageBubbleProps(string Text, Action<Element> Children);

public static class MessageBubble
{
    public static Element Create(ComponentSetup setup, MessageBubbleProps props)
    {
        var bubble = setup.AddBox(new Rect(8f, 8f, 240f, 64f), Color.White, cornerRadius: 12f);
        bubble.AddText(new Point(12f, 12f), props.Text, new Font("Segoe UI", 14f), Color.Black); // Placed from the bubble.
        props.Children(bubble); // the caller's children, where this Component wants them

        return bubble;
    }
}

var bubble = window.Mount(MessageBubble.Create, new MessageBubbleProps("Hello", static parent => parent.Mount(Badge, "New")));
bubble.Remove(); // unmounts it
```

```mermaid
sequenceDiagram
    participant App
    participant W as Window
    participant C as Component
    App->>W: Mount(component, props)
    W->>C: run once with a setup
    C->>C: add one Element, mount children, subscribe, OnCleanup
    C-->>W: the Element
    W-->>App: the Element
    App->>W: element.Remove()
    W->>C: end subscriptions, run cleanup (children first)
    W->>W: remove the Elements
```

- A Component mounts children with `setup.Mount` or `element.Mount`.
- It adds exactly one Element through its setup and puts everything else inside it.
- Unmounting is removing that Element, or any Element above it. Closing the window unmounts everything.
- Cleanup runs children before parents, each exactly once; within one Component, subscriptions end first and `OnCleanup` work runs last registered first.
- A Signal or Signal Collection subscription made while the Component runs ends at unmount, and its target stays alive until then.
- A Component that throws while it runs leaves behind none of the Elements and subscriptions it made through its setup or inside its Elements. Its Elements are removed before its cleanups run. What it added elsewhere, such as through the window, stays.
- In a debug build, Hot Reload unmounts a changed Component and mounts it again into the same Element (see `10-developer-tools.md`).
- `MountEach` mounts one child Component for each item of a Signal Collection (see `05-state-and-signals.md`).

A Component binds Signals to the Elements it builds (see `05-state-and-signals.md`), and those Bindings end at unmount, as do the Wake-ups it creates for timed work (see `07-frame-loop.md`). Styles are not built yet.

## The Environment

Values that many Components need, such as services and the Command registry, are read from the **Environment** instead of being passed through every layer of props (ADR-0018). Themes will arrive through the same mechanism.

A value is found by its type. An app provides values when it creates a window, and a Component can provide others to its own subtree.

```csharp
var environment = EnvironmentValues.Empty
    .With<IMessageService>(new MessageService());

using var window = new Window(platform, gpu, new WindowOptions("Chat", new PixelSize(800, 600)) { Environment = environment });

static Element Preview(ComponentSetup setup, Message sample)
{
    setup.Provide<IMessageService>(new PretendMessageService()); // For this subtree only.
    var box = setup.AddBox(new Rect(8f, 8f, 240f, 80f), Color.White);
    box.Mount(MessageBubble, sample);

    return box;
}

static Element MessageBubble(ComponentSetup setup, Message message)
{
    var service = setup.Environment.Get<IMessageService>();             // Fails, naming the type, when nothing provides it.
    var hasAvatars = setup.Environment.TryGet<IAvatars>(out var avatars); // Asks without failing.
    // ...
}
```

The nearest provider wins, and what a Component provides reaches nothing beside or above it:

```mermaid
flowchart TD
    W["Window<br/>IMessageService = MessageService"]
    W --> A["MessageBubble<br/>reads MessageService"]
    W --> P["Preview<br/>provides PretendMessageService"]
    P --> B["MessageBubble<br/>reads PretendMessageService"]
    W --> C["MessageBubble<br/>reads MessageService"]
```

- A Component calls `setup.Provide` before it adds its Element; calling it afterwards throws.
- The values belong to the Component's Element and everything inside it, including children its caller passes in and Components mounted there later, such as with `element.Mount`.
- A Component that returns a child Component passes its values on to that child.
- A value is read by exactly the type it was provided as. `With(new MessageService())` is read as `MessageService`, so name the interface, as above, when readers ask for the interface. Two values of one type hide each other, so give values with different meanings different types.
- `setup.Environment` is an `EnvironmentValues` that never changes. A Component that needs a value after it has run, for example in a callback, keeps the value or keeps `setup.Environment`. Reading allocates nothing.

### What the window provides

| Type | Value |
| --- | --- |
| `CommandRegistry` | A registry of the window's own |
| `FrameQueue` | The Frame Queue the window drains at each frame |
| `AnimationClock` | The Animation Clock of the window, for Wake-ups (see `07-frame-loop.md`) |
| `IPictureDecoder` | The decoder of the platform, for encoded pictures |
| `Window` | The window itself |

A value the app provides for one of these types replaces the window's, for example one `CommandRegistry` shared between windows. Code outside a Component reads the same values from `window.Environment`:

```csharp
window.Environment.Get<CommandRegistry>().Register<SendMessage>(command => composer.Send(command.Text));
```

### Values that change

The Environment itself does not change. A value that changes over time is provided as a **Signal**: every reader gets the same Signal and subscribes the Elements that show it, so a write updates those Elements and nothing else. No Component runs again.

```csharp
public sealed record Accent(Signal<Color> Color); // A type of its own, so another Signal<Color> does not hide it.

using var frames = new FrameQueue(); // Before the Signals, if other threads write them.
var accent = new Accent(new Signal<Color>(Color.Black));
var environment = EnvironmentValues.Empty.With(accent);

static Element Dot(ComponentSetup setup, Rect bounds)
{
    var color = setup.Environment.Get<Accent>().Color;
    var box = setup.AddBox(bounds, color.Value, cornerRadius: bounds.Width / 2f);
    box.BindFill(color);

    return box;
}

accent.Color.Value = Color.White; // Recolors the dots; presents one frame.
```

## How Elements are stored

Most .NET UI frameworks (WPF, Avalonia, MAUI) make each Element a heap object with a property store. Gooey stores Element data as structs in arrays and addresses each Element by an integer ID (ADR-0003).

```mermaid
flowchart LR
    subgraph Conventional["Conventional: one object per Element"]
        direction TB
        O1["Message object"] --> L1["Line object"] --> S1["string"]
        O1 --> L2["Line object"] --> S2["string"]
        O2["Message object"] --> L3["Line object"] --> S3["string"]
    end
    subgraph Gooey["Gooey: structs in arrays"]
        direction TB
        T["Top[]: 0, 64, 112, ..."]
        H["LineCount[]: 3, 1, 4, ..."]
        F["FirstLine[]: 0, 3, 4, ..."]
        X["Text: one char[] for all lines"]
    end
```

Walking `Top[]` to find the visible messages reads one contiguous block of memory. Walking objects follows a pointer per Element, and every object is one more thing the garbage collector has to trace.

Users never see the arrays. They write Components and get typed handles; the storage is an implementation detail behind them.

### What the Chat List spike measured

The spike in `prototypes/chat-list-spike/` built a 100,000-message Chat List both ways. The struct arrays allocated 0 bytes in every frame and caused no garbage collections, while the object version allocated up to 36 KB per frame and caused several collections in 30 seconds, so ADR-0003 is accepted. See [03 Rendering](03-rendering.md) for the renderer side.
