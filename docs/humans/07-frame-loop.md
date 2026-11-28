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

## The zero-allocation rule

A steady frame allocates 0 bytes (ADR-0005). In practice this means:

- Style builders, Theme resolution and container queries run when something changes, not per frame.
- Behaviors and Interceptors run when an Input Event arrives, not per frame.
- Animations are data that the framework advances in one pass over arrays; there are no per-frame callbacks (ADR-0009).
- GPU buffers are mapped once and written in place every frame.
- Diagnostics write into a preallocated ring buffer, the Frame Timeline (ADR-0011).

CI enforces the rule with `GC.GetAllocatedBytesForCurrentThread` around each frame of each Scenario (ADR-0012). The Chat List spike's measurement loop in `prototypes/chat-list-spike/Common/FrameRecorder.cs` is the first version of that check.
