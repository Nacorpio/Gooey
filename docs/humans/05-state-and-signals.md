# 05 State and Signals

A **Signal** holds one piece of app state. Elements that read a Signal update when it changes, and nothing else does. There is no virtual DOM, no re-render of a Component and no tree diff (ADR-0017).

## How a change reaches the screen

```mermaid
sequenceDiagram
    participant Worker as Model stream (any thread)
    participant Queue as Frame queue
    participant Signal as Signal<string>
    participant Text as Text Element
    participant Frame as Next frame

    Worker->>Queue: reply.Value = text so far
    Note over Queue: writes from other threads wait<br/>for the next frame boundary
    Queue->>Signal: apply at frame start
    Signal->>Text: apply the Binding (one Element)
    Text->>Frame: mark itself changed
    Frame->>Frame: shape that Text only
    Frame->>Frame: redraw only the pixels it covered and covers
```

Compare this with the React model, where a state change re-runs the Component's render function and diffs the old and new trees. That allocates a new tree on every update, which breaks the zero-allocation rule (ADR-0005).

## Example: streaming an Agent response

```csharp
// On the UI thread, once, after the window exists:
var reply = new Signal<string>("");
window.Mount(Reply, reply);

static Element Reply(ComponentSetup setup, Signal<string> reply)
{
    var text = setup.AddText(new Point(8f, 8f), "", new Font("Segoe UI", 14f), Color.Black);
    text.BindContent(reply);

    return text;
}

// On any thread, many times per second:
var text = new StringBuilder();
await foreach (var token in model.StreamAsync(prompt))
    reply.Value = text.Append(token).ToString();
```

One streamed token updates one text Element: only that Text is shaped again and only its region is redrawn. The token stream Scenario checks this on every change (see `07-frame-loop.md`). A reply wraps into lines at the width its layout gives it, and the Chat List around it can be a virtualized list (see the guide to Elements); the Chat List Component itself is planned.

## Binding a Signal to an Element

A **Binding** applies a Signal to one property of an Element. Every settable property of a Box and a Text has a generated `Bind` method:

```csharp
static Element Bubble(ComponentSetup setup, Signal<string> reply)
{
    var box = setup.AddBox(new Rect(8f, 8f, 320f, 48f), Color.White, cornerRadius: 12f);
    box.AddText(new Point(12f, 14f), "", new Font("Segoe UI", 16f), Color.Black).BindContent(reply); // Placed from the Box.

    return box;
}
```

| Element | Methods |
|---|---|
| Box | `BindBounds`, `BindFill`, `BindCornerRadius` |
| Text | `BindContent`, `BindFont`, `BindColor`, `BindOrigin` |

- The property gets the current value at once, so a mounted Component shows it in its first frame.
- `Bounds` and `Origin` are measured from the parent (see `02-elements-and-components.md`), so a bound position moves the Element with everything inside it.
- A write updates only the bound Elements. The Component does not run again and nothing is diffed.
- A write of an equal value presents no frame. Several writes before a frame present one frame with the last value.
- A Binding ends when its Element is removed, when the Component that was running while it was made is unmounted, or when the `IDisposable` it returned is disposed.
- Binding the same property twice leaves both Bindings in place; each write sets the property. Dispose the first one to replace it.
- A write to a bound Signal allocates nothing.

### Your own properties

An app or Extension marks the properties of its own Element handles with `[SignalBindable]`, and the same generator writes the method. Reference `Gooey.Generators` as an analyzer, as for Commands.

```csharp
public readonly partial struct Meter(Box bar)
{
    public Box Bar { get; } = bar;

    [SignalBindable]
    public float Level
    {
        get => Bar.Bounds.Width / 40f;
        set
        {
            var box = Bar;
            box.Bounds = box.Bounds with { Width = value * 40f };
        }
    }

    public static implicit operator Element(Meter meter) => meter.Bar; // The Binding ends with this Element.
}

meter.BindLevel(level);
```

The generator reports an error at each property it cannot bind:

| Diagnostic | The property |
|---|---|
| `GOOEY0101` | has no set accessor, or only an init-only one |
| `GOOEY0102` | is static, an indexer or an explicit interface implementation |
| `GOOEY0103` | is not in a top-level, non-generic partial class or struct (extension blocks included) |
| `GOOEY0104` | is in a type with no implicit conversion to `Element` |
| `GOOEY0105` | is in a struct that is not readonly, so a Binding would set a copy |
| `GOOEY0106` | has a type no Signal can hold: a reference, a ref struct or a pointer |

For something that is no property, call `Element.Bind` directly, which the generated methods call too:

```csharp
Element element = box;
element.Bind(online, box, static (box, online) => box.Fill = online ? Color.White : Color.Black);
```

## Subscribing in code

Code that is no Element can subscribe directly:

```csharp
var unread = new Signal<int>(0);
using var subscription = unread.Subscribe(badge, static (badge, count) => badge.Show(count));

unread.Value = 3; // Calls badge.Show(3).
unread.Value = 3; // Equal value: no one is notified.
```

- A write notifies subscribers only when the new value differs from the current one.
- The Signal holds `badge` weakly, so a subscription never keeps its target alive; once `badge` is collected, its subscription ends. The callback is `static` and receives the target as a parameter, so it does not capture `badge` either.
- Disposing the subscription stops its notifications. A subscriber may dispose it while it is being notified.
- A subscription made while a Component runs belongs to that Component: it ends when the Component is unmounted, and the Component keeps its target alive until then (see `02-elements-and-components.md`).
- Reading and writing a Signal allocate nothing once subscribers are in place.

## Writes from other threads

The UI thread owns a **Frame Queue**. A Signal created on that thread applies a write from the UI thread at once, and queues a write from any other thread until the frame loop drains the queue at the next frame boundary:

```csharp
using var frames = new FrameQueue(); // On the UI thread, before the Signals it reads.
var reply = new Signal<string>("");

_ = Task.Run(async () =>
{
    var text = new StringBuilder();
    await foreach (var token in model.StreamAsync(prompt))
        reply.Value = text.Append(token).ToString(); // Queued, not applied.
});

frames.Drain(); // At the frame boundary: applies the queued writes and notifies subscribers.
```

- Several writes to one Signal between two drains notify its subscribers once, with the last value. A stream of 50 tokens in one frame costs one update.
- Queued Signals are applied in the order of their first write since the last drain.
- Queueing and draining allocate nothing once the queue has grown to fit one frame's writes, unless a write throws.
- A queued write can throw, for example when a subscriber or a Binding sets a negative corner radius. The drain still applies every other queued write, then throws: the original exception when one write failed, or an `AggregateException` with all of them, in queue order, when several did. In a `Window`, the frame that drained the queue still presents the changes, then the exception leaves that frame.
- A Signal created on a thread without a Frame Queue writes directly on every thread. Tests can create a Frame Queue and call `Drain` without opening a window.
- A `Window` drains the Frame Queue of its UI thread at the start of every frame, and creates one when the thread has none (`window.FrameQueue`). A queued write requests a frame, so an idle window applies it too. Create Signals after the window, or create the Frame Queue first yourself; a bound Signal without one throws when another thread writes it.

A background thread keeps its own copy of the state it builds, as `text` does above, and writes the result. Reading `Value` there, as in `reply.Value += token`, returns the value of the last drain, so tokens written since then would be lost. Reads belong on the UI thread.

## Why did it update? Invalidation Causes

Every write that changes a Signal is recorded as an **Invalidation Cause** at the moment it happens, because the reason for an update cannot be worked out afterwards. A test or a tool opens an `InvalidationCauseLog` and reads the causes back in order:

```csharp
using var log = InvalidationCauseLog.Start(capacity: 1024);

unread.Value = 3;

foreach (var cause in log.ToArray())
    Console.WriteLine($"#{cause.Sequence}: Signal {cause.SignalId} ({cause.Reason})");
```

- A log records the writes applied on the thread that started it. Start it on the UI thread: a write queued from another thread is applied there when the Frame Queue is drained, so the log records it at that moment, and writes that other threads apply to their own state stay out of it.
- The log is a ring buffer allocated when it starts: when it is full, each new cause replaces the oldest one.
- While no log is open, a write pays one branch for this, and recording allocates nothing either way.
- A cause names the Signal by its `Id` and says why it changed, but never holds the written value, so message text and field values stay out of diagnostics (ADR-0011).

A log also records what changes a window. Such a cause names the Element by `ElementId`, together with the `Window.Id` of its window, and says what happened: added, changed, removed or moved. A new background, a resize and `Invalidate()` name `ElementId.Root`, the window itself. A Signal write concerns no Element when it happens, so its `WindowId` is `0`; the Element changes it leads to follow it in sequence.

```mermaid
flowchart LR
    Write["unread.Value = 3<br/>SignalWrite, SignalId"] --> Set["text.Content = ...<br/>ElementChanged, WindowId, Element"]
    Set --> Frame["Frame redraws the<br/>Damage of that Element"]
```

```csharp
foreach (var cause in log.ToArray())
{
    if (cause.WindowId == window.Id && cause.Element == badge.Id)
        Console.WriteLine($"#{cause.Sequence}: {cause.Reason}");
}
```

## Signal Collections

A Chat List of 100,000 messages is backed by a **Signal Collection**, which reports each insert, removal and move on its own:

```mermaid
flowchart LR
    Add["messages.Add(m)"] --> Event["Inserted at index 100,000"]
    Event --> List["Chat List<br/>updates its height prefix sum"]
    List --> Visible{"Is the new item<br/>on screen?"}
    Visible -- yes --> Realize["Lay out and draw one item"]
    Visible -- no --> Nothing["Nothing else happens"]
```

Each edit reports one `CollectionChange<T>`: its kind (`Insert`, `Remove`, `Move` or `Replace`), the index it affected, the index a moved item came from, and the items involved.

```csharp
var messages = new SignalCollection<Message>();
using var subscription = messages.Subscribe(chatList, static (chatList, change) => chatList.Apply(change));

messages.Add(welcome);          // Insert at 0.
messages.Insert(0, pinned);     // Insert at 0.
messages.Move(1, 0);            // Move from 1 to 0.
messages[1] = pinned with { Read = true }; // Replace at 1.
messages.RemoveAt(0);           // Remove at 0.
messages.Clear();               // Remove of each item, last first, reported together.

using (messages.BeginBatch())
{
    messages.Add(first);
    messages.Add(second);
} // Both Inserts are reported here, in order.
```

- Each change's indices refer to the collection just before that change, so applying the changes in the order they arrive keeps a copy of the list in step.
- Edits inside a batch are reported together, in order, when the batch ends. Batches can nest; the outermost one reports.
- Replacing an item with an equal one, or moving an item to its own index, reports nothing.
- Subscriptions hold their target weakly, like a Signal's, and reporting a change allocates nothing once subscribers are in place.
- A subscriber is told only about the edits made after it subscribed, even when it subscribes during a batch, so a copy of the items it takes at that moment stays in step.
- A subscriber that throws does not keep changes from the others; its exception is thrown once every change has been reported.
- Each edit is an Invalidation Cause carrying the collection's `Id`.
- Edits from other threads follow the Signal rule: a collection created on the UI thread queues them in the Frame Queue, and the drain applies them in order and reports them together, like a batch. The queue holds the edit, not a change, so each index is checked against the collection as it is at the drain; an edit whose index is out of range by then is discarded. `Add` from another thread appends to the collection as it is at the drain, so it is the safe way to stream items in.

## One Component per item

A Component shows a Signal Collection by mounting one child Component for each item. The item is the child's props:

```csharp
sealed record Message(float Top, string Body);

static Element Row(ComponentSetup setup, Message message) =>
    setup.AddText(new Point(16f, message.Top), message.Body, new Font("Segoe UI", 14f), Color.Black);

static Element Conversation(ComponentSetup setup, SignalCollection<Message> messages)
{
    var panel = setup.AddBox(new Rect(0f, 0f, 320f, 480f), Color.White);
    panel.MountEach(messages, Row); // A Group inside the panel that holds one Row per message.

    return panel;
}

var messages = new SignalCollection<Message>(); // After the window, so other threads' edits are queued.
window.Mount(Conversation, messages);
messages.Add(new Message(16f, "Hello"));        // Runs Row once. No other Row runs or is shaped.
```

`MountEach` is on `Window`, `Element`, `Box`, `Text` and `ComponentSetup`. It adds a **Group**, an Element that draws nothing, and returns it, so the rows keep their place among their siblings.

```mermaid
flowchart LR
    Edit["Edit of the collection"] --> Kind{"Kind"}
    Kind -- Insert --> Mount["Mount one child<br/>and move it to its place"]
    Kind -- Remove --> Unmount["Remove one child<br/>and run its cleanup"]
    Kind -- Move --> Move["Move one child<br/>nothing runs or is shaped"]
    Kind -- Replace --> Swap["Remove the old child,<br/>mount one for the new item"]
    Mount --> Frame["One frame, however many edits"]
    Unmount --> Frame
    Move --> Frame
    Swap --> Frame
```

- A child runs once. To change what a row shows without replacing it, keep that state in Signals the item holds.
- Resetting the list is `Clear` and then `Add`, inside a batch.
- Edits from another thread are applied at the next frame boundary, in the order they were made. As for Signals, a queued edit requests that frame.
- Each edit is an Invalidation Cause with the collection's `Id`.
- Removing the Group, or any Element above it, unmounts every child and ends the subscription to the collection.
- Order is draw order. Rows are placed from the Group, which `Position` moves with all of them. A row stays where it was built until the Group gets a Layout, such as `list.Layout = new StackLayout()`, which stacks the rows in the order of their items. Every item gets a child, visible or not; use `MountVirtual` for a list long enough that only the items in view should (see the guide to Elements).
- A child removed through its own Element stays away until its item is replaced, and a child that throws when a later edit mounts it leaves its item without one. Edits keep landing in the right places either way. A child that throws while `MountEach` mounts the first items fails the whole `MountEach`, which leaves nothing behind.

`MountEach` uses only public APIs (`AddGroup`, `Mount`, `MoveBefore`, `MoveToEnd`, `IsRemoved` and `Subscribe`), so an app or Extension can write a list of its own that treats changes differently.

## The Environment

Values that many Components need, such as the Theme, services and the Command registry, are read from the **Environment** instead of being passed through every Component. A subtree can provide its own values, for example its own Theme. A value that changes over time is provided as a Signal, so only the Elements that read it update.

```csharp
var connection = setup.Environment.Get<Connection>();
```

See [The Environment in 02 Elements and Components](02-elements-and-components.md#the-environment).

## Undo and redo

Edits that a user can take back go through one **Undo Stack** per document, from `Gooey.Components`. Every editor of the document applies its edits through the same stack, so undo works across views. Provide the stack through the Environment and bind its Commands once:

```csharp
var undo = new UndoStack();
undo.RegisterCommands(registry);                 // edit.undo and edit.redo
var environment = EnvironmentValues.Empty.With(undo);

// An edit is a Do and an Undo that are inverses of each other.
undo.Apply(new(() => title.Value = "Groceries", () => title.Value = previous, "Rename list"));

// A Transaction groups edits into one step.
using (undo.BeginTransaction("Move three cards"))
{
    foreach (var card in selection)
        undo.Apply(new(() => card.MoveTo(target), () => card.MoveTo(card.Column)));
}
```

```mermaid
flowchart LR
    Apply["Apply(edit)"] --> Do["edit.Do runs"]
    Do --> Join{"same key, same maker,<br/>inside the window?"}
    Join -- yes --> Last["joins the newest step"]
    Join -- no --> New["new step"]
    New --> Redo["redo history cleared"]
    Last --> Redo
    Undo["edit.undo"] -- "newest step, last edit first" --> RedoList["redo history"]
    RedoList -- "edit.redo" --> Apply2["step runs again, first edit first"]
```

- Edits with the same `CoalesceKey` that follow each other within `CoalesceWindow` (500 ms by default) are one step, which suits typing and nudging. A step that was undone and redone, or made by a Transaction, never takes more edits.
- A new edit clears the redo history.
- An Agent passes its name to `Apply` or `BeginTransaction`. Its steps are on the same stack, `UndoEntry.Agent` carries the name for the Agent Badge, and its edits never join the user's.
- `Do` and `Undo` must not apply edits of their own: the stack refuses that. An `Undo` while a Transaction is open does nothing, and an exception from an edit reaches the caller and leaves the step where it was.
