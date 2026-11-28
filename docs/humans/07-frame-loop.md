# 07 The frame loop

## Two Render Modes

```mermaid
stateDiagram-v2
    [*] --> OnDemand
    OnDemand: On Demand<br/>draw only when invalidated
    Continuous: Continuous<br/>draw every display refresh,<br/>fixed-timestep updates
    OnDemand --> Continuous: an Element requests it<br/>(Animation, streaming, game view)
    Continuous --> OnDemand: the last request ends
    OnDemand --> OnDemand: invalidation draws one frame
```

An idle chat app in On Demand mode uses no GPU time. A running Animation, a streaming response or a game view switches the window to Continuous mode until the last one ends (ADR-0007).

## Threads

```mermaid
flowchart LR
    subgraph Others["Any thread"]
        Model["Model stream"]
        Agent["Agent calls"]
        Tasks["Background tasks"]
    end
    subgraph UI["UI thread, once per frame"]
        Drain["Drain queue"] --> Route["Route input"] --> Animate["Advance Animations"] --> Layout["Layout"] --> Record["Record draw data"]
    end
    subgraph RenderThread["Render thread"]
        Compositor["Transform, opacity and clip Animations"] --> Present["Submit and present"]
    end
    Others -- "Signal writes, Commands" --> Drain
    Record --> Compositor
```

Work from other threads never touches Elements directly. It is queued and applied at the start of the next frame, so layout and drawing always see a consistent tree.

## One frame, today

The first window (`docs/specs/core-framework/issues/10-window-clears-on-render-thread.md`) builds the hand-over between the two threads. The core's `Window` talks to the operating system only through `IPlatform` and `IPlatformWindow`, and to the GPU only through `IGpuBackend` and `IGpuSurface`; `Gooey.Platform.Windows` and `Gooey.Rendering.D3D12` implement them (ADR-0016, ADR-0021).

```mermaid
sequenceDiagram
    participant App
    participant UI as UI thread (Window)
    participant OS as IPlatformWindow
    participant RT as Render thread
    participant GPU as IGpuSurface
    App->>UI: window.Background = blue
    UI->>OS: RequestFrame() (coalesced)
    OS->>UI: OnFrameRequested()
    UI->>UI: build an immutable FramePacket
    UI->>RT: hand over the packet (a newer one replaces an unclaimed one)
    RT->>GPU: WaitUntilReady() (waitable swap chain)
    RT->>GPU: Render(packet): clear, present
    RT->>RT: add a FrameRecord to the Frame Timeline
```

```csharp
var platform = new Win32Platform();
using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(800, 600)));
window.Background = new Color(0.16f, 0.38f, 0.72f);
platform.Run();
```

- Any number of changes before a frame runs present one frame. An idle window presents none; a resize to a new size presents one, and resizing to the same size or minimizing presents none.
- The render thread creates, uses and releases the GPU surface. The UI thread never touches GPU objects.
- When the UI thread waits for the render thread (`window.Flush()`, closing the window), it waits through `IPlatform.Wait`, which keeps handling the messages a swap chain sends to its window, so the two threads cannot deadlock.
- `window.Timeline` counts presented frames and keeps, per frame, the time and bytes allocated on each thread.

## The zero-allocation rule

A steady frame allocates 0 bytes (ADR-0005). In practice this means:

- Style builders, Theme resolution and container queries run when something changes, not per frame.
- Behaviors and Interceptors run when an Input Event arrives, not per frame.
- Animations are data that the framework advances in one pass over arrays; there are no per-frame callbacks (ADR-0009).
- GPU buffers are mapped once and written in place every frame.
- Diagnostics write into a preallocated ring buffer, the Frame Timeline (ADR-0011).

CI enforces the rule with `GC.GetAllocatedBytesForCurrentThread` around each frame of each Scenario (ADR-0012). The Chat List spike's measurement loop in `prototypes/chat-list-spike/Common/FrameRecorder.cs` is the first version of that check.
