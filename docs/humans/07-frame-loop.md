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

An idle chat app in On Demand mode uses no GPU time. A running Animation or a game view switches the window to Continuous mode until the last one ends (ADR-0007).

Continuous mode arrives with Animations in M6. Until then every window is On Demand, and a streamed response needs no other mode: each write requests one frame, and writes that arrive before it share it.

## Threads

```mermaid
flowchart LR
    subgraph Others["Any thread"]
        Model["Model stream"]
        Agent["Agent calls"]
        Tasks["Background tasks"]
    end
    subgraph UI["UI thread, once per frame"]
        Drain["Drain queue"] --> Wake["Run due Wake-ups"] --> Route["Route input"] --> Animate["Advance Animations"] --> Layout["Layout"] --> Record["Record draw data"]
    end
    subgraph RenderThread["Render thread"]
        Compositor["Transform, opacity and clip Animations"] --> Present["Submit and present"]
    end
    Others -- "Signal writes, Commands" --> Drain
    Record --> Compositor
```

Work from other threads never touches Elements directly. It is queued and applied at the start of the next frame, so layout and drawing always see a consistent tree.

## One frame, today

The first window (`docs/specs/core-framework/issues/10-window-clears-on-render-thread.md`) builds the hand-over between the two threads, and the Box (ticket 12) and the Text (ticket 13) give each frame a draw list of quads and Glyph Runs. The core's `Window` talks to the operating system only through `IPlatform` and `IPlatformWindow`, and to the GPU only through `IGpuBackend` and `IGpuSurface`; `Gooey.Platform.Windows` and `Gooey.Rendering.D3D12` implement them (ADR-0016, ADR-0021).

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
    UI->>UI: shape changed Texts, run Layout, break lines,<br/>build an immutable FramePacket with the Damage of what changed
    UI->>RT: hand over the packet (a newer one replaces an unclaimed one)
    RT->>GPU: WaitUntilReady() (waitable swap chain)
    RT->>GPU: Render(packet): redraw the damaged regions, present
    RT->>RT: add a FrameRecord to the Frame Timeline
```

```csharp
var platform = new Win32Platform();
using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(800, 600)));
window.Background = new Color(0.16f, 0.38f, 0.72f);
platform.Run();
```

- Any number of changes before a frame runs present one frame. An idle window presents none; a resize to a new size presents one, and resizing to the same size or minimizing presents none.
- A frame redraws only its **Damage**: the pixels that changed Elements, and Elements moved with a parent, covered before and cover now. A resize, a new background or `window.Invalidate()` redraws everything; a change made through the window or an Element needs no `Invalidate()`. A packet that replaces one the render thread never took also takes over its Damage. A change that is not visible, such as one outside the window, presents a frame with no Damage. See `03-rendering.md`.
- The render thread creates, uses and releases the GPU surface. The UI thread never touches GPU objects. Before it creates its operating system window, a new window calls `IGpuBackend.Prepare`, so a backend can create its device on a thread-pool thread while the window opens; the render thread then takes that device over and is the only thread that uses it.
- When the UI thread waits for the render thread (`window.Flush()`, closing the window), it waits through `IPlatform.Wait`, which keeps handling the messages a swap chain sends to its window, so the two threads cannot deadlock.
- `window.Timeline` counts presented frames and keeps, per frame, the time and bytes allocated on each thread, and the `Stopwatch` timestamp at which presenting finished. The NativeAOT smoke app times its cold start from the first frame's timestamp (see `03-rendering.md`).
- Each frame starts by draining `window.FrameQueue`, so Signal writes from other threads land before the frame is built, never in the middle of it. The first write to enter an empty queue requests a frame; if the drain changes nothing, no frame is presented. A Hot Reload update waits in the same queue, so Components are mounted again at a frame boundary (see `10-developer-tools.md`).
- Before it records the draw list, the frame shapes what changed of the Texts, runs Layout where a change affects it, then breaks each Text into lines at the width it got. A Layout that throws fails the frame after it is handed over (see `02-elements-and-components.md`).
- Right after the drain, the frame runs the Wake-ups of `window.AnimationClock` that are due (see below).

## Wake-ups

Timed work, such as a blinking caret, the frames of an animated image or "5 min ago" turning into "6 min ago", needs no Continuous mode. A Component asks its window's **Animation Clock** for a **Wake-up** at a given time, and the window sleeps until the earliest one (ADR-0007, ADR-0009). Each window has one clock, which Components read from the Environment.

```csharp
static Element Caret(ComponentSetup setup, Rect bounds)
{
    var caret = setup.AddBox(bounds, Color.Black);
    var clock = setup.Environment.Get<AnimationClock>();
    clock.Schedule(TimeSpan.FromMilliseconds(530), caret, static (caret, wakeUp) =>
    {
        caret.Fill = caret.Fill == Color.Black ? Color.White : Color.Black;
        wakeUp.ScheduleAt(wakeUp.Due + TimeSpan.FromMilliseconds(530));
    });

    return caret; // Unmounting the Component disposes the Wake-up.
}
```

```mermaid
sequenceDiagram
    participant C as Component
    participant Clock as AnimationClock
    participant OS as IPlatformWindow
    participant UI as Window
    C->>Clock: Schedule(530 ms)
    Clock->>OS: RequestFrameAfter(530 ms)
    Note over OS: sleeps, together with messages and input
    OS->>UI: OnFrameRequested()
    UI->>UI: drain the Frame Queue
    UI->>Clock: run the due Wake-ups
    Clock->>C: caret changes, schedules itself again
    Clock->>OS: RequestFrameAfter(the rest until the earliest)
    UI->>UI: build a frame only if something changed
```

- A Wake-up runs on the UI thread at the start of the first frame at which its time has come, never before. A platform may call early; the clock checks its own time and asks for the rest.
- A Wake-up that changes nothing presents no frame, and a window with no Wake-up and no change presents none at all.
- `Cancel` takes a scheduled run back; `Dispose` ends the Wake-up. A Wake-up created while a Component runs is disposed when the Component is unmounted, so create it there and schedule it again whenever needed.
- Scheduling an existing Wake-up again allocates nothing. Repeat from `wakeUp.Due`, not from the current time, so the rhythm does not drift. A Wake-up runs at most once a frame, so one that fell behind catches up one run a frame; work that would rather skip compares `Due` with `clock.Now`.
- `Pause`, `Resume`, `Step` and `Rate` stop, step and slow the clock. `Rate` scales time against the platform's time source; it does not scale `Step`.

### The wait behind the platform

The wait is part of the platform interface (ADR-0016): `IPlatformWindow.RequestFrameAfter` replaces a window's one delayed request, and `IPlatform.Time` is the `TimeProvider` the clock reads.

| Platform | How it waits |
| --- | --- |
| `Win32Platform.Run` | `MsgWaitForMultipleObjectsEx` on messages, input and a high-resolution waitable timer set to the earliest request, without polling. |
| A modal loop of Windows (dragging or resizing a window), or an app's own message loop | A `WM_TIMER` message per window, with the coarser precision of Windows timers (about 16 ms). |
| `HeadlessPlatform` | `RunPendingFrames` runs what is due and never waits; `Run` sleeps until a request or the earliest delayed one; `TimeUntilNextWake` tells a test what the platform waits for. |

A test needs no real time:

```csharp
using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(320, 200));
headless.Window.Mount(Caret, new Rect(8f, 8f, 2f, 16f));
headless.RenderFrames();

headless.Window.AnimationClock.Pause();
headless.Window.AnimationClock.Step(TimeSpan.FromMilliseconds(530));
headless.RenderFrames(); // The caret blinks and one frame is presented.
```

A `ManualTimeProvider`, passed to `HeadlessWindow`, controls the platform's time source instead, which also makes `Rate` deterministic.

## Testing a window headlessly

`Gooey.Testing` opens a window with no operating system window behind it. Its frames run only when the test calls `RenderFrames`, which runs the requested frame and waits for the render thread to present it. The same `Window` runs as in an app; only the platform and, if the test wants, the GPU backend differ.

```mermaid
flowchart LR
    Test["Test"] -- "change the window,<br/>RenderFrames()" --> Window["Window<br/>(HeadlessPlatform)"]
    Window -- "FramePacket" --> Choice{"GPU backend"}
    Choice -- "RecordingGpuBackend" --> Draw["Recorded draw lists:<br/>exact asserts, no pixels"]
    Choice -- "Direct3D 12 on WARP" --> Pixels["Offscreen texture:<br/>Capture() pixels, golden images"]
    Window -- "FrameRecord per frame" --> Timeline["Frame Timeline:<br/>frames, times, allocations,<br/>picture uploads"]
```

```csharp
// Exact asserts on what was drawn, without a GPU.
var gpu = new RecordingGpuBackend();
using var recorded = new HeadlessWindow(gpu, new PixelSize(320, 200));
recorded.Window.Background = Color.Black;
recorded.RenderFrames();
Debug.Assert(gpu.LastFrame.ClearColor == Color.Black);

// Real pixels through Direct3D 12 on the WARP software adapter, the same on every machine and on CI.
using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
headless.RenderFrames();
Debug.Assert(headless.Timeline.FramesPresented == 1);
GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "cleared-window.png"));
```

- `Direct3D12Backend { UseWarp = true }` skips hardware adapters. A window without a native surface renders into an offscreen texture, which `Capture()` reads back.
- A golden image is an 8-bit RGBA PNG stored with the tests. On a mismatch, `GoldenImage.AssertMatches` throws with the number of differing pixels and the largest difference, and writes `<name>.actual.png` and `<name>.diff.png` (differing pixels in red) to `golden-failures` in the test output. To accept a new look, review the actual image and copy it over the reference.
- CI runs these tests on every change: an idle headless window presents 0 frames, steady frames allocate 0 bytes on both threads, and the cleared window matches its golden image.

## The zero-allocation rule

A steady frame allocates 0 bytes (ADR-0005). In practice this means:

- Style builders, Theme resolution and container queries run when something changes, not per frame.
- Behaviors and Interceptors run when an Input Event arrives, not per frame.
- Animations are data that the framework advances in one pass over arrays; there are no per-frame callbacks (ADR-0009).
- GPU buffers are mapped once and written in place every frame.
- Diagnostics write into a preallocated ring buffer, the Frame Timeline (ADR-0011).

CI enforces the rule with `GC.GetAllocatedBytesForCurrentThread` around the frames of each Scenario (ADR-0012).

## The token stream Scenario

A **Scenario** runs real Components in a headless window and is judged against a Performance Budget. `scenarios/Gooey.Scenarios` holds the first: one Text of a dense 1920 by 1080 window (360 cards, over 1,400 Elements) bound to a Signal that a background thread writes at 100 tokens per second.

```mermaid
sequenceDiagram
    participant S as TokenStreamScenario
    participant Clock as AnimationClock (paused)
    participant P as Producer thread
    participant W as Window
    S->>Clock: Step one refresh of a 120 Hz display
    S->>P: write the tokens that are due
    P->>W: reply.Value, queued in the Frame Queue
    S->>W: run the frame and wait until it is presented
    W-->>S: Frame Timeline record: shaped Texts, bytes
```

Time comes from the paused Animation Clock, so every run writes the same tokens and presents the same frames. A caret that blinks on a Wake-up adds frames without a new token.

| Gate | Budget | Judged by |
| --- | --- | --- |
| 99th percentile frame time | under 8 ms | `eng/Measure-TokenStream.ps1`, against the runner type's baseline and the base commit |
| Ticks without a new token | 0 bytes | the app and `TokenStreamScenarioTests` |
| Frames with a new token, over 10 s of streaming | an exact number of bytes | `eng/Measure-TokenStream.ps1` |
| Shaping and Damage | only the streaming Text | the app and `TokenStreamScenarioTests` |

```powershell
dotnet publish scenarios/Gooey.Scenarios/Gooey.Scenarios.csproj -c Release -r win-x64 -o artifacts/scenarios
./eng/Measure-TokenStream.ps1 -Executable artifacts/scenarios/Gooey.Scenarios.exe -Runner reference
```

A growing reply is the one thing that allocates: its glyph array doubles when it runs out of room, twice in the measured 10 seconds.

## Layout benchmarks

Layout has its own gate, measured in isolation on dense trees (ADR-0012). The BenchmarkDotNet app `benchmarks/Gooey.Benchmarks` builds each tree once and then lays it out again in a loop, over one fake monospace font and a backend that draws nothing, so that what is measured is Gooey and not DirectWrite or a GPU. A measurement is one frame, which is the smallest unit the public API can run, so it includes placing the Elements and writing the draw list around the layout.

| Benchmark | Tree |
| --- | --- |
| `StackLayoutBenchmarks.Relayout` | a column of 1,000 rows of 10 Boxes, 11,001 Elements |
| `FlexLayoutBenchmarks.Relayout` | 100 wrapping flex rows of 40 growing and shrinking Boxes, 4,101 Elements |
| `WrappedTextBenchmarks.Relayout`, `RelayoutAtANewWidth` | 300 paragraphs of 300 characters; the second changes the width, so every Text breaks into lines again |
| `PositioningBenchmarks.Relayout` | 3,000 Boxes, a third relative and a tenth absolute with a z-index |
| `VirtualListBenchmarks.Relayout`, `Scroll` | a list of 100,000 items; `Scroll` moves the view so that rows come and go |

| Gate | Limit | Judged by |
| --- | --- | --- |
| Allocations of a frame that lays out a tree again | 0 bytes | `eng/Measure-Layout.ps1` on every benchmark, and `Gooey.Benchmarks.dll --allocations` in the build job, which takes seconds |
| Mean time of each benchmark | the baseline of the runner type plus its tolerance (25 %) | `eng/Measure-Layout.ps1` |
| Mean time of each benchmark against the base commit, on the same machine | at most 15 % slower | `eng/Measure-Layout.ps1 -BaseExecutable` |

```powershell
dotnet publish benchmarks/Gooey.Benchmarks/Gooey.Benchmarks.csproj -c Release -o artifacts/benchmarks
./eng/Measure-Layout.ps1 -Executable artifacts/benchmarks/Gooey.Benchmarks.dll -Runner reference
```

The script runs the app in rounds, takes the median of each benchmark's mean, and prints the lines to store in `eng/performance-baselines.json` for a runner type that has none yet. The benchmarks run in the JIT, as BenchmarkDotNet needs, so the app is published without NativeAOT.
