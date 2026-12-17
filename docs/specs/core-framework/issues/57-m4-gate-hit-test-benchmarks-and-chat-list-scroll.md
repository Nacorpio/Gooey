# 57: M4 gate: hit-test benchmarks and the Chat List scroll Scenario

Status: ready-for-agent
Type: task
Blocked by: 49, 53

**What to build:** M4 is done when the CI gate of the milestone passes: hit testing has baselines, and scrolling 100,000 messages allocates nothing.

- [ ] BenchmarkDotNet benchmarks cover hit testing in a dense tree (5,000 Elements, nested and clipped) and route dispatch with Interceptors and Behaviors, with baselines in `eng/performance-baselines.json` and a zero-allocation limit.
- [x] A Scenario scrolls a virtualized list of 100,000 messages by wheel and by pointer movement, and CI fails when a frame allocates more than 0 bytes.
- [x] The gate also checks that idle input (no event) draws 0 frames and costs nothing.
- [x] `docs/humans/04-input.md` is checked against the real API: every code sample compiles in a test or is marked as a sketch.

## Comments

- **Not done:** the timing baselines of `HitTestBenchmarks.HitTest` and `DispatchBenchmarks.Move` in `eng/performance-baselines.json`. They must be recorded on `github-windows-2025`, which the Linux box that wrote them is not; `eng/Measure-Layout.ps1` warns about a benchmark with no baseline and prints the medians to store after the first CI run. Their zero-byte gate applies already (`allocatedBytes: 0`, checked by `--allocations` in the `test` job, which measured 0 B in 200 frames for both on Linux). The box stays unchecked, so the ticket stays `ready-for-agent`.
- **Benchmarks:** `DenseInputTree` (in `Gooey.Testing`, 5,000 Elements: a root, 10 panels, 100 groups and 4,889 leaves, nested, clipped and rounded) with `HitTestBenchmarks` (64 hit tests per run) and `DispatchBenchmarks` (64 pointer moves through Interceptors on the root, panels and groups and Behaviors on groups and every fourth leaf).
- **Scenario:** `ChatListScrollScenario` takes delegates for the wheel, the pointer move and the frame, so `ChatListScrollScenarioTests` run it over fake fonts and a recording backend. `ChatListScrollRun.Check` is the gate: 600 wheel steps down, 300 up, 600 pointer moves and 120 idle steps must allocate 0 bytes (UI thread plus render thread), the wheel must present every frame, the pointer must present some, and idle steps must present none. CI runs it as `Gooey.Scenarios.exe --chat-scroll`.
- **Unverified without Windows:** the Direct3D 12 run (`--chat-scroll` in the `performance` job) and the render-thread bytes of that backend. The tests count the UI thread only, because `RecordingGpuBackend` copies each frame (about 33 KB) on the render thread; a test shows that the gate counts the render thread when asked.
- **Docs check:** `DocumentationSamplesTests` compiles every `csharp` fence of `docs/humans/04-input.md` together with the Command generator, over a context of the names the guide uses (`window`, `button`, `registry` and so on); a fence marked `csharp sketch` is skipped. Drift fixed: the key Behavior sample used an undefined `Append`, the Command sample called `Send` on a Box, two sentences said Behaviors, Interceptors and key reports were not built yet, and the XML summary of `Window.HitTest` said rounded corners are not part of a hit (they are). No sample is a sketch today.
