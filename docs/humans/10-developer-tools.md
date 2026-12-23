# 10 Developer tools

Gooey has **Hot Reload**, which shows a code change in a running app, and two developer tools: the **Inspector**, for looking into a running app, and the **Element Reviewer**, for judging a new Component before it ships. Hot Reload is built. The two tools are planned; their specs are `docs/specs/developer-tools/` and `docs/specs/element-reviewer/`.

## Hot Reload

Edit a Component while a debug build runs, and the window shows the change without a restart, through .NET Hot Reload (ADR-0018). Run the app with `dotnet watch`, or under a debugger in an IDE that supports Hot Reload. The app needs no code for it: Gooey declares a `MetadataUpdateHandler`, which .NET calls after each update.

```mermaid
sequenceDiagram
    participant Dev as Developer
    participant Net as .NET Hot Reload
    participant HR as HotReload
    participant W as Window (UI thread)
    Dev->>Net: save a changed file
    Net->>Net: replace the changed methods
    Net->>HR: UpdateApplication(changed types), on any thread
    HR->>W: queue the update in the Frame Queue
    W->>W: next frame: ask the Strategy which Components are affected
    W->>W: unmount them (cleanup runs), mount them again<br/>same props, Environment, place and Element handle
    W->>W: present the frame
```

A Component runs only once (see `02-elements-and-components.md`), so new code shows only when the Component is mounted again. Because every Component is mounted again as a whole, its cleanup must undo everything its setup did, which it already must for `Remove`.

### Which Components are affected

| The update changed | Mounted again |
| --- | --- |
| A type that declares mounted Components (their lambdas and local functions included) | Those Components; the Components around them do not run |
| Any other type, such as a helper or a props record, or unknown types | Every Component |

When a Component and one inside it are both affected, the outer one is mounted again, which mounts the inner one once. A Component that returns the Element of a child Component (`return setup.Mount(...)`) is mounted again together with it.

The default rule, `DeclaringTypeHotReloadStrategy`, cannot see calls: if a type declares Components and also holds helpers that Components of other types call, a change to a helper mounts only the Components of that type. Set another `IHotReloadStrategy` to choose differently:

```csharp
public sealed class Everything : IHotReloadStrategy
{
    public Predicate<Delegate> SelectAffected(IReadOnlyList<Type>? updatedTypes, IReadOnlySet<Type> componentTypes) => static _ => true;
}

HotReload.Strategy = new Everything();
```

### What survives

| Survives | Is created again or lost |
| --- | --- |
| Signals and Signal Collections kept outside the Component: in services, in props, in a Component that is not affected | Signals and other state the Component creates in its setup |
| The props, and the Environment the Component was mounted in | Elements, subscriptions, Bindings and cleanup of the Component and everything inside it |
| The `Element` handle the Component returned, and its place among its siblings | Elements and Bindings that other code gave that Element after the Component returned, unless that code runs again |
| Elements that no Component built, such as ones added with `window.AddBox` | |

Only Components run again. Code that ran once outside them, such as `Main`, does not, so a change there shows after a restart. A method that a Signal subscription or a Binding calls uses the new code from the next call.

### When a Component throws

A Component that throws while it is mounted again leaves an empty Element in its place; the app and the other Components keep running. The failure is raised as `HotReload.Failed`, or written to the standard error stream and the debugger while nothing handles it. The next update tries the Component again, whatever it changed.

```csharp
HotReload.Failed += failure => log.Error(failure.Exception, "A Component failed after an update.");
```

### Release builds

Hot Reload follows the `MetadataUpdaterSupport` property of the app's build, which the .NET SDK sets to `false` in every configuration but `Debug`. `HotReload.IsSupported` is then `false`: Gooey keeps no record of mounted Components, and trimming and NativeAOT remove the code. `eng/Test-HotReloadTrimmed.ps1` checks this on the NativeAOT smoke app. Frames cost the same in both builds; a debug build keeps one record for each mounted Component.

## The Flight Recorder

The Frame Timeline always keeps the most recent frames. The Flight Recorder watches it, and when a frame takes longer than its budget on the UI thread or the render thread, it saves the frames that led up to it to a JSON file. A developer then sees what the app did in the seconds before the stutter, with the time and allocations of each frame, and which frames missed.

```mermaid
flowchart LR
    Frame["Render thread presents a frame"] --> Timeline["Frame Timeline ring buffer"]
    Timeline --> Check{"Over budget on either thread?"}
    Check -- no --> Next["Nothing happens"]
    Check -- yes --> Mark["Mark the first miss of a burst<br/>wake the writer thread"]
    Mark --> Settle["Writer waits Settle<br/>so one burst is one file"]
    Settle --> File["flight-....json in the folder<br/>oldest files beyond MaxFiles are deleted"]
```

Checking a frame allocates nothing and takes a lock for a few instructions. The file is written on a thread of its own, so a save never delays a frame. A miss that is still waiting when the window is disposed is saved first.

```csharp
var options = new WindowOptions("Chat", new PixelSize(800, 600))
{
    FlightRecorder = new FlightRecorderOptions(Path.Combine(Path.GetTempPath(), "chat-flight"))
    {
        Duration = TimeSpan.FromSeconds(5),   // How far back from the first miss a file reaches.
        FrameBudget = TimeSpan.FromMilliseconds(16.6),
        MaxFiles = 10,
    },
};

using var window = new Window(platform, gpu, options);
window.FlightRecorder!.Saved += path => log.Warning("Missed a frame, saved {Path}", path);
```

A file has a `version` and is read back with `FlightRecording.Read`. Each frame holds its `inputLatencyTicks`, the input latency below (`0` for a frame with no Input Event), so a stutter can be matched with the key or pointer input that led to it; a file saved before that member existed reads with no latency. The version changes only when a member changes meaning or is removed. A file never holds more frames than the Frame Timeline keeps, (512 by default), so a very high frame rate shortens `Duration`.

```csharp
var recording = FlightRecording.Read(path);
foreach (var frame in recording.Frames.Where(static frame => frame.Missed))
    Console.WriteLine($"Frame {frame.Record.FrameNumber}: {frame.Record.UiTime.TotalMilliseconds:F1} ms on the UI thread");
```

## Input latency

Each `FrameRecord` has an `InputLatency`: the time from the platform receiving the oldest Input Event the frame contains until the render thread finished presenting the frame. It is the key-to-photon or pointer-to-photon latency of that frame, measured with the `Stopwatch` timestamp the platform puts on every Input Event when it receives it. A frame that contains no Input Event, such as an animation frame, has `TimeSpan.Zero`.

```mermaid
flowchart LR
    Receive["Platform receives the event<br/>(Stopwatch timestamp)"] --> Dispatch["UI thread dispatches it<br/>Behaviors change Elements"]
    Dispatch --> Build["UI thread builds the frame packet"]
    Build --> Present["Render thread presents the frame"]
    Present --> Latency["InputLatency =<br/>present - oldest receipt"]
```

When several events arrive before one frame, the frame reports the latency of the oldest, so a burst shows the worst wait a user saw. An event that changes nothing asks for no frame and is not counted toward a later one. Recording a frame allocates nothing.

```csharp
Span<FrameRecord> frames = stackalloc FrameRecord[64];
var count = window.Timeline.CopyRecent(frames);

var latencies = new List<double>();
foreach (var frame in frames[..count])
{
    if (frame.InputLatency > TimeSpan.Zero)
        latencies.Add(frame.InputLatency.TotalMilliseconds);
}

latencies.Sort();
Console.WriteLine($"median {latencies[latencies.Count / 2]:F1} ms, worst {latencies[^1]:F1} ms");
```

CI runs the input latency Scenario (`Gooey.Scenarios.exe --input-latency`), which sends 1,000 key presses and 1,000 pointer moves to a dense 1920 x 1080 window, each followed by the frame it changes, and prints the median and the 99th percentile of each. `eng/Measure-InputLatency.ps1` repeats it in 11 processes, takes the median of the 99th percentiles, and fails when it is more than `inputLatency.pairedTolerance` slower than the base commit on the same machine, or more than the tolerance past the runner's baseline in `eng/performance-baselines.json`. A runner with no baseline yet only gets a warning, so its first runs can record one. Read the 99th percentile first: a median of a few milliseconds with a 99th percentile several times larger means some frames wait for a long layout, a shape or a glyph upload.

## The Inspector

The Inspector works like the developer tools in Chromium-based browsers such as Brave. It shows the Element tree of a running app, and a **Property Grid** in which you can change an Element's properties and see the result at once.

```mermaid
flowchart LR
    subgraph App["Running app"]
        Store["Element store"]
        Timeline["Frame Timeline"]
        Channel["Diagnostics channel<br/>(idle until connected)"]
    end
    subgraph Inspector["Inspector (separate process)"]
        Tree["Component tree<br/>select, search, hover to highlight"]
        Grid["Property Grid<br/>edit properties, Styles, Tokens live"]
        Styles["Resolved Styles per Part"]
        Input["Input routes"]
        Frames["Frame Timeline and Flight Recorder"]
    end
    Store <--> Channel
    Timeline --> Channel
    Channel <--> Tree
    Channel <--> Grid
    Channel --> Styles
    Channel --> Input
    Channel --> Frames
```

| Browser developer tools | Gooey Inspector |
| --- | --- |
| Elements panel (DOM tree) | Component tree, with the Element tree underneath |
| Styles panel, edit CSS live | Property Grid: properties, Style per Part, Style Variant, Tokens, edited live |
| Computed panel | Resolved Style row and layout bounds |
| Event listeners | Input route: Interceptors and Behaviors, and which one handled the event |
| Performance panel | Frame Timeline, per phase, with allocations |
| Accessibility panel | Automation Tree |
| Element picker | Hover or click in the app to select the Element |

The Inspector runs in its own process and talks to the app over a local diagnostics channel, so an app pays nothing while no Inspector is connected (ADR-0011). An edit in the Property Grid is sent as a change request and applied at the next frame boundary, like any other write from outside the UI thread.

## The Element Reviewer

The Element Reviewer opens when a new Component has been implemented. It shows the Component in a set of Scenarios and asks the reviewer, page by page, what they think of how it looks.

```mermaid
flowchart TD
    Start["New Component implemented"] --> Gallery["Show the Component in Scenarios<br/>states, Style Variants, Theme Variants,<br/>sizes, right-to-left, long text, high contrast"]
    Gallery --> Grid["Property Grid beside it<br/>change properties and watch it update"]
    Grid --> Wizard["Paged review wizard"]
    Wizard --> Q1["Page: overall look"]
    Q1 --> Q2["Page: states (hover, pressed, focus, disabled)"]
    Q2 --> Q3["Page: Theme Variants and contrast"]
    Q3 --> Q4["Page: sizes and long content"]
    Q4 --> Result["Saved review<br/>answers, comments and screenshots"]
```

The answers are stored next to the Component, so later changes can be compared against the review that approved it.

What the reviewer covers beyond the wizard (the full, numbered list is in `docs/specs/element-reviewer/spec.md`):

- **Coverage generated for you**: the state matrix from the Component's metadata, stress content (empty, huge, mixed scripts, right-to-left), DPI scales, high contrast, reduced motion, dense full-screen context, and loading and error states.
- **Feel, not just pixels**: a live playground for mouse, keyboard, touch and pen; a slowed or stepped Animation Clock; a measured input-latency readout; a keyboard-only page; a screen reader preview.
- **Numbers and regressions**: the Component's Scenario results against its budget, pixel-snapping and blur detection, and a visual diff against the last approved review.
- **A wizard that compares**: ratings plus comments, old versus new side by side, comments pinned to a region, pages that adapt to the Component kind, save and resume.
- **Workflow**: `dotnet gooey review <Component>`, a CI check for built-in Components, reviews as Markdown plus images, negative answers turned into issues, Property Grid settings exported as code or a UI Document, Theme hot reload, an Agent pre-review, several reviewers, and public APIs for Extensions to add pages, checks and editors.

## The route of an Input Event

When a button does not react, or the wrong thing does, the question is which Interceptors and Behaviors the Input Event reached, and which one handled it. The window's `InputRoute` log answers it. It records nothing until a tool asks it to, and while it is off, an event costs one comparison on the dispatch path and allocates nothing.

```mermaid
flowchart LR
    Event["Input Event dispatched"] --> On{"InputRoute recording?"}
    On -- no --> Run["Run the route as usual"]
    On -- yes --> Begin["Begin a record:<br/>kind, target, time, frames presented"]
    Begin --> Run
    Run --> Step["Each Interceptor and Behavior reached<br/>adds a step, before it runs"]
    Step --> End["End: mark the handler<br/>keep the record in the ring"]
```

The log keeps the last 256 events, with up to 32 Interceptors and Behaviors each, in buffers that `Start` allocates once. Recording copies references, not names, so it allocates nothing. Names are resolved when a step is read: the label the app set, else the type name of a Behavior, else `Interceptor<PointerInput>` for an Interceptor. Set labels where handlers are attached.

```csharp
box.Intercept<PointerInput>(static (in PointerInput pointer, ref InputContext context) =>
{
    if (pointer.Button == PointerButtons.Secondary)
        context.Handle();
}, label: "block-secondary");

box.AddBehavior(new Counts { Label = "press-counter" });

window.InputRoute.Start();
```

Read the records like the Frame Timeline, oldest first, into spans you own. A record has the kind of the event, its target, whether it was handled, and `FrameNumber`: the number of the first frame presented after the event, so the event can be matched with the `FrameRecord` it led to (the record also has the `Stopwatch` timestamp of the dispatch).

```csharp
Span<InputRouteRecord> events = stackalloc InputRouteRecord[8];
Span<InputRouteStep> steps = stackalloc InputRouteStep[InputRouteLog.MaxStepsPerEvent];

var count = window.InputRoute.CopyRecent(events);
var last = events[count - 1];
var stepCount = window.InputRoute.CopySteps(last, steps);

Console.WriteLine($"{last.PointerKind} on {last.Target}, led to frame {last.FrameNumber}");
foreach (var step in steps[..stepCount])
    Console.WriteLine($"  {step.Phase,-9} {step.Label}{(step.IsHandled ? "  <- handled it" : "")}");
```

A handled event shows the handler as its last step: an Interceptor handled it when no Behavior is listed, and a Behavior did when the last step is a Behavior. An event that nothing handled lists every handler it reached, and an event over an Element with no handlers has no steps. An event whose handler throws is not recorded. Call `Stop` to leave the log readable but stop recording.
