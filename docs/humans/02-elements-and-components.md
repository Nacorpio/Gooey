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

A **Layout** places the children of a window or an Element. Without one, children stay where they are put. Two Layouts are built in: `StackLayout` places children one after another along one axis, and `FlexLayout` (below) does what CSS flexbox does. A Text breaks into lines through the same protocol (below). Positioning, scrolling and the virtualized list build on it (ADR-0028).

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
| Is a Text | Its lines, broken at the largest width allowed, rounded up to whole pixels |
| Has a Layout | What the Layout measures |
| Is an Image | The size of its Picture |
| Anything else | Nothing, unless the constraints ask for more |

- A parent's Layout ignores the position a child was given. `Bounds`, `Position` and `Origin` still return what the app set, and removing the Layout puts the children back there. `LayoutBounds`, `WindowPosition` and `Text.Bounds` say where an Element is.
- A Group in a Layout takes room only if it has a Layout of its own. Give the Group that `MountEach` returns one to stack its rows.
- Directions are logical: a Layout places a child from its **start**. The Flow Direction of the Element decides which side of the screen that is (below).
- A child may carry values for the Layout of its parent, such as how many columns it spans (see `09-extending-gooey.md`).
- Layout runs once before a frame, and only for what a change affects.

### Text has lines

A Text under a Layout takes the width it is given and the height its lines need. So a reply that is still streaming grows downward and pushes what follows it. A Text that no Layout places is as wide as its content, and only line break characters end its lines.

```csharp
var reply = window.AddBox(new Rect(8f, 8f, 480f, 600f), Color.White);
reply.Layout = new StackLayout { Gap = 4f };

var text = reply.AddText(default, "", new Font("Segoe UI", 14f), Color.Black);
text.BindContent(tokens);                       // Grows line by line.
reply.AddBox(new Rect(0f, 0f, 0f, 2f), Color.Black); // Always right below the last line.

var title = reply.AddText(default, "A long title that must stay on one line", new Font("Segoe UI", 16f), Color.Black);
title.Wrapping = TextWrapping.SingleLine;       // Runs past the edge instead of wrapping.
```

- **Where lines end.** Where Unicode line breaking (UAX 14) allows: after spaces and hyphens, between Chinese characters, never before closing punctuation. A word too wide for a whole line is broken between grapheme clusters, so a letter keeps its accents and an emoji sequence stays whole. `window.LineBreaker` replaces the rule (see `09-extending-gooey.md`).
- **Explicit breaks.** A line feed, a carriage return (with or without a line feed), a vertical tab, a form feed, U+0085, U+2028 and U+2029 end a line. A Text that ends in one has an empty last line. With `TextWrapping.SingleLine` each is drawn as a space.
- **Spaces.** The spaces that end a line take no room and may reach past the edge. A tab is drawn as one space; there are no tab stops.
- **Bounds.** The width is that of the longest line, or what the Layout gives; the height is that of all lines. A horizontal stack gives its children as much width as they want, so a Text in it does not wrap.
- **Not built yet.** Centering and right alignment, justification, ellipsis, a largest number of lines, hyphens drawn at a soft hyphen, and the Unicode bidirectional algorithm: the words of a right-to-left paragraph follow each other from right to left, but a phrase in the other direction inside it, or inside a left-to-right paragraph, keeps neither its word order nor its punctuation.

```mermaid
flowchart TD
    Change["A child is added, removed, moved or resized,<br/>or a Text or Picture changes size"] --> Parent["Invalidate the parent's Layout"]
    Parent --> Fixed{"Can its size depend<br/>on its content?"}
    Fixed -- "yes: no size of its own" --> Up["Invalidate its parent too"]
    Up --> Fixed
    Fixed -- "no: window, Text, both sizes given,<br/>or no Layout above" --> Pass["The next pass starts here"]
    Pass --> Skip["Subtrees with unchanged size and content<br/>are not measured or arranged again"]
```

- Each Invalidation Cause says why Layout ran: `LayoutChanged`, `LayoutChildrenChanged`, `LayoutSizeChanged` or `FlowDirectionChanged`, with the Element.
- Changing a color lays out nothing. Layout that ends in the same places adds no Damage. A steady frame with Layout allocates 0 bytes.

## Flexbox

`FlexLayout` is CSS flexbox written with start and end (`docs/specs/core-framework/issues/26-flexbox-with-logical-directions.md`). Properties of the layout describe the container; **layout properties** that each child sets describe the item.

| CSS | Gooey |
| --- | --- |
| `flex-direction: row` / `column` | `Axis = LayoutAxis.Horizontal` (default) / `Vertical` |
| `flex-wrap: wrap` | `Wrap = true` |
| `column-gap`, `row-gap` | `ColumnGap`, `RowGap` |
| `padding` | `Padding = new LayoutInsets(start, top, end, bottom)` |
| `justify-content` | `Justification` |
| `align-items` | `Alignment` |
| `align-content` | `LineAlignment` |
| `flex-grow`, `flex-shrink`, `flex-basis` | `FlexLayout.Grow`, `Shrink`, `Basis` |
| `align-self` | `FlexLayout.SelfAlignment` |
| `margin` | `FlexLayout.Margin` |
| `min-width`, `min-height`, `max-width`, `max-height` | `FlexLayout.MinWidth`, `MinHeight`, `MaxWidth`, `MaxHeight` |
| `width`, `height` | The size the Element was given, `0` meaning `auto` |
| `direction` | `FlowDirection` of the window or an Element |

An app shell with a chat column:

```csharp
window.Layout = new FlexLayout { Axis = LayoutAxis.Vertical };
window.AddBox(new Rect(0f, 0f, 0f, 48f), Color.Black);          // The title bar.

Element body = window.AddGroup();
body.Layout = new FlexLayout();
body.SetLayoutValue(FlexLayout.Grow, 1f);                       // Takes the rest of the window,
body.SetLayoutValue(FlexLayout.MinHeight, 0f);                  // even when its content is taller.

body.AddBox(new Rect(0f, 0f, 240f, 0f), Color.White);           // The sidebar.

Element chat = body.AddGroup();
chat.Layout = new FlexLayout
{
    Axis = LayoutAxis.Vertical,
    Justification = LayoutDistribution.End,                     // Messages sit at the bottom.
    Padding = new LayoutInsets(12f),
    RowGap = 8f,
};
chat.SetLayoutValue(FlexLayout.Grow, 1f);
chat.SetLayoutValue(FlexLayout.MinWidth, 0f);

Element mine = chat.AddGroup();                                 // One message of the user's,
mine.Layout = new FlexLayout { Justification = LayoutDistribution.End }; // at the end of its row.
Element bubble = mine.AddBox(default, Color.White, cornerRadius: 12f);
bubble.Layout = new FlexLayout { Padding = new LayoutInsets(12f, 8f, 12f, 8f) };
bubble.AddText(default, "Ship it", new Font("Segoe UI", 14f), Color.Black);
```

How a line is sized:

```mermaid
flowchart TD
    Base["Each child starts from its Basis,<br/>else its own size, else its content"] --> Lines["With Wrap, split into lines<br/>where the next child does not fit"]
    Lines --> Free{"Room left on the line?"}
    Free -- "free room" --> Grow["Share it by Grow"]
    Free -- "too little" --> Shrink["Take it by Shrink times size"]
    Grow --> Limits["Stop at minimum and maximum,<br/>share the rest again"]
    Shrink --> Limits
    Limits --> Pixels["Round edges to whole pixels"]
    Pixels --> Across["Measure each child across the line,<br/>then align and justify"]
```

- **A child does not shrink below its content.** As in CSS (`min-width: auto`), a Text that wraps shrinks to its longest word and keeps the height of its lines, a Text that stays on one line keeps that line, and a nested layout keeps what it needs. Set `MinWidth` or `MinHeight` to `0` on a child that may cut its content off, such as the part of an app that will scroll. Unless that child clips with `Overflow` (see "Clipping and scrolling" below), such content is drawn past it.
- Sizes count as with `box-sizing: border-box`: a given width includes the padding, and a child never gets narrower than its padding.
- Edges are rounded to whole pixels, so three equal shares of 100 are 33, 34 and 33 with no seam, where a browser keeps fractions.
- **Not built yet:** reversed directions and wrap, automatic margins, baseline alignment, percentages, `order`, and minimum or maximum sizes under a parent that is not a flex layout.

## Right-to-left subtrees

Layouts only speak of start and end. The **Flow Direction** of an Element says which side of the screen the start is on, and every Element below inherits it until one sets its own:

```csharp
window.FlowDirection = FlowDirection.Mirrored;   // The app reads right to left, for Arabic or Hebrew.
code.FlowDirection = FlowDirection.Standard;     // A code view inside it stays left to right.
```

```mermaid
flowchart LR
    Layout["Layout places a child<br/>at Start = 10"] --> Direction{"Flow Direction of<br/>the parent"}
    Direction -- Standard --> L["10 from the left edge"]
    Direction -- Mirrored --> R["10 from the right edge"]
```

- Every Layout mirrors, built-in or your own, without a line of code: the framework turns start into a side in one place.
- Paddings, margins, gaps, justification and alignment mirror with it. Margins follow the Flow Direction of the parent that lays the child out.
- Changing it places children again without measuring anything.
- Only what a Layout places is mirrored. Positions given under a parent without a Layout stay, and a Text draws its line from the left edge of its rectangle, even when stretched wider than the line.

## Positioning and stacking

`Positioning` takes an Element out of the normal flow, or shifts it within it. Its `Offsets` are logical, so they mirror with the Flow Direction:

```csharp
badge.Positioning = Positioning.Absolute;
badge.Offsets = new PositionOffsets(Top: -4f, End: -4f);   // Over the end corner of the card.
menu.Positioning = Positioning.Fixed;                      // Placed within the window, whatever its ancestors do.
menu.Offsets = new PositionOffsets(Start: 8f, Top: 8f);
menu.ZIndex = 10;                                          // Above everything with a lower z-index.
```

| Positioning | Where it goes | Room in the parent's Layout |
| --- | --- | --- |
| `Static` | Where the parent's Layout puts it | Yes |
| `Relative` | Where the Layout puts it, then moved by its offsets | Yes, as if not moved |
| `Absolute` | By its offsets within the nearest positioned ancestor, or the window | No |
| `Fixed` | By its offsets within the window | No |

- An axis with both offsets and no size of its own fills what they leave. An axis with no offsets keeps the position the Element was given or the Layout would have chosen.
- A start offset wins over an end offset for a relative Element.
- Changing a position or a stacking order lays out and redraws only what it affects. A window with no positioned Element and no z-index draws in tree order and pays nothing for any of it.

```mermaid
flowchart TD
    Tree["Elements in tree order"] --> Any{"Any positioned Element<br/>or z-index?"}
    Any -- No --> Plain["Draw in tree order"]
    Any -- Yes --> Contexts["Group into stacking contexts"]
    Contexts --> Order["Negative z-index, then Elements in the flow,<br/>then z-index 0 and positioned, then positive z-index"]
```

Stacking follows CSS. A z-index counts on a positioned Element, and on a child of an Element with a Layout. It starts a stacking context: the Element and everything below it are drawn as one layer, so a descendant cannot rise above a layer of a higher z-index outside it. A positioned Element without a z-index starts none, and its descendants take part in the order of the ancestor context.

## Clipping and scrolling

`Overflow` says what happens to content that does not fit. `Clip` cuts the Element and everything below it at its rectangle, including the rounded corners of a Box. `Scroll` also lets the app move the content with `ScrollOffset`:

```csharp
list.Overflow = Overflow.Scroll;
list.ScrollOffset = new Point(0f, 120f);   // The content moves up by 120 pixels. Nothing is measured again.
var content = list.ScrollContentSize;       // What the children cover from the start and top.
var viewport = list.ScrollViewportSize;     // The size of the list itself.

// The offset is a Signal away from a Binding.
list.BindScrollOffset(offset);

header.Positioning = Positioning.Sticky;    // Stays at the top of the list while its section is in view.
header.Offsets = new PositionOffsets(Top: 0f);
```

```mermaid
flowchart LR
    Layout["Layout places children<br/>(only when something changed)"] --> Origins
    Offset["ScrollOffset"] --> Clamp["Keep inside the content:<br/>0 to content size less viewport"]
    Clamp --> Origins["Draw list: origin of a child =<br/>parent origin + its rectangle<br/>+ scroll shift of the parent<br/>+ its own sticky shift"]
    Origins --> Clips["Clips: each Element that clips<br/>adds one, cut by those around it"]
    Clips --> Draw["Each quad, Glyph Run and Image quad<br/>names its clip, which the pixel shader applies"]
```

- The X offset is logical: it moves the content toward the start, so a right-to-left subtree scrolls from the other edge. Reading `ScrollOffset` gives the offset kept inside the content, and a bound Signal can ask for any value.
- Scrolling changes origins when the draw list is written, so it runs no layout, and only the Elements it moves are damaged. A scrolled frame allocates 0 bytes.
- A clip is a rectangle and the rounded rectangle of the innermost Element that rounds any corners. Nested clips cut each other's rectangles. The pixel shader blends the edge over one pixel, as it does for a quad, so a rounded clip has no jagged corner.
- A fixed Element escapes the clips of its ancestors, and an absolute one is clipped by the Elements down from its reference.
- A sticky Element keeps its `Offsets` from the edge of the nearest scrolling ancestor while its parent is in view, and leaves with the end of the parent. Its place from before the last frame is what `WindowPosition` reads.
- Not built: scroll chaining, snapping, scrollbars, overscroll, and wheel, drag and keyboard scrolling, which arrive with input.

## Virtualized lists

A list of 100,000 items builds only the items in view. `MountVirtual` is `MountEach` for a long list: the Component of an item runs for as many children as fit in the view, and a child that scrolls out is reused for an item that scrolls in.

```csharp
static Element Row(ComponentSetup setup, VirtualItem<Message> item)
{
    var row = setup.AddBox(new Rect(0f, 0f, 0f, 24f), Color.White);
    var text = row.AddText(new Point(8f, 4f), "", new Font("Segoe UI", 12f), Color.Black);

    // The Component runs once for this child, and the Signal changes each time it shows another item.
    ((Element)text).Bind(item.Item, text, static (text, message) => text.Content = message.Body);

    return row;
}

var scroller = window.AddBox(new Rect(0f, 0f, 400f, 600f), Color.White);
scroller.Overflow = Overflow.Scroll;

var layout = new VirtualListLayout { EstimatedItemHeight = 24f };
var list = scroller.MountVirtual(messages, Row, layout);   // 'messages' is a SignalCollection<Message>.

layout.ScrollToItem(list, 5000);                           // Item 5000 is at the top of the view.
```

```mermaid
flowchart TD
    Scroll["ScrollOffset changes<br/>or the view is resized"] --> View["Viewport of the list:<br/>the view of the scrolling ancestor"]
    View --> Layout["VirtualListLayout.Arrange reads<br/>only the items in view and a margin"]
    Layout -->|"children[i]"| Realize{"Child for item i?"}
    Realize -->|"shown"| Keep["Use it"]
    Realize -->|"no"| Reuse["Reuse a hidden child, or the one<br/>that left the view farthest away,<br/>and write its Item and Index Signals"]
    Layout --> Measure["Measure each: record the height"]
    Measure --> Anchor["Items above the view differ from the estimate?<br/>ScrollBy the difference"]
    Anchor --> Release["Children no layout read are hidden<br/>and wait for another item"]
```

- The list is as large as its items: the estimate for each item that was never built, and its height for those that were. The scroller shows the whole list, and the item at the top of the view stays at the same pixel when items above it are measured.
- Insert, removal and move on the collection are followed on their own. The layout keeps the heights it measured with the right items, and the children show their items again at the next frame.
- A virtualized Component binds to the Signals of its `VirtualItem` instead of reading its item once, because it runs once for a child and the child shows many items. What it reads from the item at the start is that of the first item it showed.
- Scrolling allocates 0 bytes once the children are built. Elements, their storage and their Components are reused; the Signals are written, which allocates nothing.
- The layout is the seam: `VirtualListLayout` reads `LayoutChildren.Viewport` and calls `ScrollBy`, and an Extension writes a grid or a tree the same way. A layout that keeps what it learned about items implements `IVirtualizingLayout` to hear each edit.
- Not built: a grid of tiles, sticky headers inside the list, wheel and keyboard scrolling (they arrive with input), and keeping the position when items above the view are removed.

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
