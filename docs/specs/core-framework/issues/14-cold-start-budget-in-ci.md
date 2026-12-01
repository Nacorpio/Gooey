# 14: Cold-start budget in CI

Status: resolved
Type: task
Blocked by: 13

**What to build:** the NativeAOT smoke app opens a window showing the rectangle and the line of text, and CI measures its time from process start to the first presented frame against the 150 ms budget of ADR-0012. This closes M1.

- [x] The smoke app shows the rounded rectangle and the line of text.
- [x] CI measures cold start to first presented frame on every change.
- [x] Timing is judged against a baseline from the same runner type with a tolerance, as the spec states; the first calibrated number on the reference machine is recorded with that machine's specifications.
- [x] The idle-window budget from ticket 11 also passes for the smoke app.
- [x] `docs/humans/` guides that describe rendering and the frame loop are checked against what M1 built, and updated where they differ.

## Comments

- The 150 ms budget is **not met** on the reference machine, so M1's cold-start exit criterion stays open. With the Box and the line of text, the NativeAOT smoke app measures 381 ms there (median of 11 runs on an otherwise idle machine; 650 to 681 ms while other applications kept the CPU about 60 % busy). Creating the hardware Direct3D 12 device and its queue takes about 330 ms of it, in the NVIDIA driver; compiling the shaders took about 30 ms and is now off the critical path. On WARP, the GitHub windows-2025 runner measures 58 ms.
- Measurement: `FrameRecord.PresentedTimestamp` marks when the render thread finished presenting a frame. The smoke app subtracts the process creation time the operating system recorded and prints `Cold start to first frame (ms): ...`. That creation time can lag the true start by one clock tick, which only overstates the cold start.
- Judging: `eng/Measure-ColdStart.ps1` runs the app once to warm the file cache, then 11 times, and fails when the median exceeds the runner type's baseline in `eng/performance-baselines.json` by more than 25 %. A median over 150 ms is a warning. The `cold-start` CI job runs it on the pinned `windows-2025` image and reports the image version. The reference baseline, with the machine's specifications, is measured by hand. The spec's "Budgets and reference hardware" section now states the tolerance and where baselines live.
- Faster start: a new `Window` calls `IGpuBackend.Prepare` before it creates its operating system window. The Direct3D 12 backend then creates the device and its queue on a thread-pool thread and compiles the shaders once per process on another, and the render thread takes the prepared device. This took the reference cold start from 438 ms to 381 ms. A prepared device that no surface takes lives until the process ends.
- Ideas for the remaining gap, none tried: present the first frames on WARP while the hardware device loads, then switch; create the pipelines during preparation too; measure what in the driver load is the NVIDIA overlay (`nvspcap64.dll` is loaded into the process).
- WARP crash found on the way: two surfaces on WARP that ran their first draw calls at the same time crashed the process in `d3d10warp.dll` (about one test run in five since ticket 12, and the CI run of 401f092). A WARP frame now holds a process-wide lock until the GPU has finished it; `WarpRenderingTests.Windows_on_WARP_render_their_first_frames_on_several_threads_at_once` crashed 9 runs of 10 before the fix and none after.
- The idle-window budget of ticket 11 (0 frames while idle) passes in the smoke app, which CI runs. The memory half of ADR-0012's idle budget (under 50 MB) is not measured yet.
- `eng/Test-StyleEnforcement.ps1` now exits with 0 on success; it used to pass on the exit code of the failing build it checks, which stopped every CI build job before the smoke app ran.
