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

Because Behaviors and Visuals never overlap, you can restyle a Button completely and it is still announced as a button by screen readers and still works for Agents (ADR-0004).

## The Element tree, today

A window holds a tree of Elements. The primitives are Box and Text, and either can hold children (`docs/specs/core-framework/issues/15-nest-elements-and-remove-them.md`).

```csharp
var card = window.AddBox(new Rect(8f, 8f, 200f, 80f), Color.White, cornerRadius: 8f);
card.AddText(new Point(16f, 16f), "Hello", new Font("Segoe UI", 16f), Color.Black);

Element element = card; // a handle to any kind of Element
element.Remove();       // removes the card and the Text in it
```

- Elements draw in tree order: a parent before its children, and earlier siblings before later ones.
- Positions do not depend on the parent. Every Element is placed from the top-left corner of the client area until layout arrives.
- Removing an Element removes its whole subtree. Using a handle to a removed Element throws `InvalidOperationException`, even after a new Element reuses its storage.
- Any number of additions and removals before a frame present one frame.

The store keeps the tree as index columns (parent, first child, siblings), and puts the index of a removed Element on a free list for the next one.

## Writing a Component

A Component is a function that runs once, builds Elements and subscribes them to Signals. It does not run again when state changes; only the Elements that read a changed Signal update (ADR-0017, ADR-0018).

```csharp
// Planned API: names and shapes will change as the framework is built.
public sealed record MessageBubbleProps(Signal<string> Text, bool Outgoing);

public static class MessageBubble
{
    public static Element Create(MessageBubbleProps props) =>
        Box.Create(new()
        {
            Variant = props.Outgoing ? "outgoing" : "incoming",
            Padding = Spacing.Token("bubble.padding"),
            Children = [Text.Create(new() { Value = props.Text })],
        });
}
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
