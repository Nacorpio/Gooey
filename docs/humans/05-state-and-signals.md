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
    Signal->>Text: notify readers (one Element)
    Text->>Text: reshape only the changed paragraph
    Text->>Frame: invalidate its own bounds
    Frame->>Frame: layout and draw that region only
```

Compare this with the React model, where a state change re-runs the Component's render function and diffs the old and new trees. That allocates a new tree on every update, which breaks the zero-allocation rule (ADR-0005).

## Example: streaming an Agent response

```csharp
// Planned API.
var reply = new Signal<string>("");

// On the UI thread, once:
var bubble = MessageBubble.Create(new(reply, Outgoing: false));

// On any thread, many times per second:
var text = new StringBuilder();
await foreach (var token in model.StreamAsync(prompt))
    reply.Value = text.Append(token).ToString();
```

One streamed token updates one text Element. The Chat List around it does not lay out again.

## Subscribing in code

Elements subscribe to the Signals they read through generated bindings. Other code can subscribe directly:

```csharp
var unread = new Signal<int>(0);
using var subscription = unread.Subscribe(badge, static (badge, count) => badge.Show(count));

unread.Value = 3; // Calls badge.Show(3).
unread.Value = 3; // Equal value: no one is notified.
```

- A write notifies subscribers only when the new value differs from the current one.
- The Signal holds `badge` weakly, so a subscription never keeps its target alive; once `badge` is collected, its subscription ends. The callback is `static` and receives the target as a parameter, so it does not capture `badge` either.
- Disposing the subscription stops its notifications. A subscriber may dispose it while it is being notified.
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
- Queueing and draining allocate nothing once the queue has grown to fit one frame's writes.
- A Signal created on a thread without a Frame Queue writes directly on every thread. Tests can create a Frame Queue and call `Drain` without opening a window.

A background thread keeps its own copy of the state it builds, as `text` does above, and writes the result. Reading `Value` there, as in `reply.Value += token`, returns the value of the last drain, so tokens written since then would be lost. Reads belong on the UI thread.

## Why did it update? Invalidation Causes

Every write that changes a Signal is recorded as an **Invalidation Cause** at the moment it happens, because the reason for an update cannot be worked out afterwards. A test or a tool opens an `InvalidationCauseLog` and reads the causes back in order:

```csharp
using var log = InvalidationCauseLog.Start(capacity: 1024);

unread.Value = 3;

foreach (var cause in log.ToArray())
    Console.WriteLine($"#{cause.Sequence}: Signal {cause.SignalId} ({cause.Reason})");
```

- The log is a ring buffer allocated when it starts: when it is full, each new cause replaces the oldest one.
- While no log is open, a write pays one branch for this, and recording allocates nothing either way.
- A cause names the Signal by its `Id` and says why it changed, but never holds the written value, so message text and field values stay out of diagnostics (ADR-0011).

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

## The Environment

Values that many Components need, such as the Theme, services and the Command registry, are read from the **Environment** instead of being passed through every Component. A subtree can provide its own values, for example its own Theme.

```csharp
// Planned API.
var connection = context.Environment.Get<Connection>();
```
