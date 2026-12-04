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

A window holds a tree of Elements. The primitives are Box, Text and Group, which draws nothing and only holds other Elements, and any of them can hold children (`docs/specs/core-framework/issues/15-nest-elements-and-remove-them.md`).

```csharp
var card = window.AddBox(new Rect(8f, 8f, 200f, 80f), Color.White, cornerRadius: 8f);
card.AddText(new Point(16f, 16f), "Hello", new Font("Segoe UI", 16f), Color.Black);

Element element = card; // a handle to any kind of Element
element.Remove();       // removes the card and the Text in it

Element toolbar = window.AddGroup();
Element first = toolbar.AddGroup();
Element second = toolbar.AddGroup();
second.MoveBefore(first); // reorders siblings, with their subtrees
second.MoveToEnd();
```

- Elements draw in tree order: a parent before its children, and earlier siblings before later ones.
- Positions do not depend on the parent. Every Element is placed from the top-left corner of the client area until layout arrives.
- Removing an Element removes its whole subtree. Using a handle to a removed Element throws `InvalidOperationException`, even after a new Element reuses its storage.
- Any number of additions, moves and removals before a frame present one frame. A move changes the order only among siblings, and runs no Component again.

The store keeps the tree as index columns (parent, first child, siblings), and puts the index of a removed Element on a free list for the next one.

## Writing a Component

A Component is a function that takes a setup and a props record, runs once, builds Elements and returns the one it added (ADR-0018). It does not run again when state changes. A static method is a Component, and so is a method of a record.

```csharp
public sealed record MessageBubbleProps(string Text, Action<Element> Children);

public static class MessageBubble
{
    public static Element Create(ComponentSetup setup, MessageBubbleProps props)
    {
        var bubble = setup.AddBox(new Rect(8f, 8f, 240f, 64f), Color.White, cornerRadius: 12f);
        bubble.AddText(new Point(20f, 20f), props.Text, new Font("Segoe UI", 14f), Color.Black);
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
- A Component that throws while it runs leaves no Elements and no subscriptions behind.
- `MountEach` mounts one child Component for each item of a Signal Collection (see `05-state-and-signals.md`).

Signal bindings, the Environment and Styles are not built yet.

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
