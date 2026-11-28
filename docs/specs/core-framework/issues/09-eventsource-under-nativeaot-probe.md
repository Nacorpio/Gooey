# 09: Probe EventSource and EventPipe under NativeAOT

Status: ready-for-agent
Type: research
Blocked by: None (can start immediately)

**What to build:** an answer to the question ADR-0011 leaves open: can the standard .NET diagnostics tools read a NativeAOT app on .NET 11, and with which publish settings? Gooey's observability depends on `dotnet-counters`, `dotnet-trace` and OpenTelemetry working without Gooey-specific setup.

- [x] A throwaway console app outside the repo, published with NativeAOT on .NET 11, emits a counter through `System.Diagnostics.Metrics`, an `ActivitySource` trace and an `EventSource` event.
- [x] Record under `## Answer`: whether `dotnet-counters` and `dotnet-trace` see each one, the publish settings needed, their cost in binary size and startup time, and every warning verbatim.
- [x] End with a recommendation for the publish settings Gooey apps should use, and for any limits ADR-0011 must state.

## Answer

Measured on 2026-11-28: Windows 10 x64 (i5-7400, 4 cores), .NET SDK 11.0.100-rc.1.26425.128 (runtime 11.0.0-rc.1), `dotnet-counters` and `dotnet-trace` 10.0.750501 installed from nuget.org as local tool-path tools. The probe was a console app outside the repo, published with `PublishAot=true` and `InvariantGlobalization=true` for `win-x64`. Every 100 ms it adds 1 to a `Counter<long>` and records a `Histogram<double>` on the Meter `Gooey.Probe`, starts and stops an `Activity` named `Navigate` on the `ActivitySource` `Gooey.Probe`, and writes event 1 of a custom `EventSource` named `Gooey-Probe`. The `dotnet-trace` providers were `Gooey-Probe,Microsoft-Diagnostics-DiagnosticSource:0x3:5:FilterAndPayloadSpecs=[AS]Gooey.Probe,System.Diagnostics.Metrics:0x3:5:Metrics=Gooey.Probe`, and the resulting `.nettrace` files were decoded with TraceEvent. The `dotnet-counters` command was `collect --counters Gooey.Probe,System.Runtime --format csv`.

### What the tools see

| Build | Listed by `dotnet-counters ps` | `dotnet-counters`: Meter | `dotnet-counters`: `System.Runtime` | `dotnet-trace`: Meter | `dotnet-trace`: `ActivitySource` | `dotnet-trace`: custom `EventSource` |
|---|---|---|---|---|---|---|
| JIT, framework-dependent (baseline) | yes | yes | yes, 20 counters | yes | yes, 70 Start and 70 Stop | yes, 65 to 70 `Tick` |
| NativeAOT, default settings | **no** | **no** | **no** | **no** | **no** | **no** |
| NativeAOT, `EventSourceSupport=true` | yes | yes | yes, the same 20 counters as JIT | yes | yes, 69 Start and 69 Stop | yes, 69 `Tick` |

- **NativeAOT with default settings exposes nothing to out-of-process tools.** The diagnostics IPC endpoint is not there: `dotnet-counters ps` does not list the process, and both `dotnet-counters collect -p <pid>` and `dotnet-trace collect -p <pid>` print no error. They wait silently and had not exited after 30 s; `dotnet-trace` prints only its provider table. The app reports the switch `System.Diagnostics.Tracing.EventSource.IsSupported=False`, and its `EventSource.Guid` is all zeros.
- **`EventSourceSupport=true` alone is enough.** With it, all three signals reach both tools with no other setting and no Gooey-specific code. The Meter needs no separate switch: `System.Diagnostics.Metrics.Meter.IsSupported` is unset and Meters work.
- **`System.Runtime` counters under NativeAOT** are the same 20 names as under JIT (GC, thread pool, CPU, working set, lock contention, timers, assemblies). The `dotnet.jit.*` counters are reported but are not meaningful in an AOT app.
- **`ActivitySource` is only visible to `dotnet-trace` through the `Microsoft-Diagnostics-DiagnosticSource` provider** with a `FilterAndPayloadSpecs` of the form `[AS]<SourceName>`. A spec of `[AS]Gooey.Probe/Navigate` is rejected at runtime, in JIT and AOT alike, with the event `DiagnosticSource: Ignoring filterAndPayloadSpec '[AS]Gooey.Probe/Navigate' because event name was invalid`. Activities carry only `Status`, `Kind` and similar fields unless the spec asks for tags.
- **In-process listeners need no switch.** With default NativeAOT settings, a `MeterListener` and an `ActivityListener`, which are what the OpenTelemetry SDK uses, received 5 of 5 measurements and 5 of 5 Activities. OpenTelemetry exporting from inside the app therefore works without `EventSourceSupport`. Only the out-of-process tools need it.
- **Turning the endpoint off at run time:** `DOTNET_EnableDiagnostics=0` hid a process built with `EventSourceSupport=true` from `dotnet-counters ps`. `DOTNET_EnableDiagnostics_IPC=0` did **not** hide it: the process was still listed.

### Cost

| Build | `Probe.exe` | `Probe.pdb` |
|---|---|---|
| NativeAOT, default | 1,433,600 B (1.37 MiB) | 7,565,312 B |
| NativeAOT, `EventSourceSupport=true` | 3,531,776 B (3.37 MiB) | 16,814,080 B |
| Difference | **+2,098,176 B (+2.0 MiB, +146 %)** | +9.2 MB |

Startup to process exit with `--exit` touched each API once. The three builds were run interleaved, 120 runs each after 5 warm-up runs. The machine was under full CPU load from other work (`Win32_Processor.LoadPercentage` was 100), so medians are noisy, and the minimum and 10th percentile are the most reliable numbers:

| Build | Wall min | Wall p10 | Wall median | CPU mean |
|---|---|---|---|---|
| NativeAOT, default | 14.5 ms | 20.0 ms | 59.9 ms | 13.7 ms |
| NativeAOT, `EventSourceSupport=true` | 19.0 ms | 24.0 ms | 70.9 ms | 17.2 ms |
| Same, with `DOTNET_EnableDiagnostics=0` | 19.2 ms | 28.5 ms | 64.7 ms | 18.4 ms |

`EventSourceSupport=true` costs about **4 to 5 ms of startup** (min and p10) and about 3.5 ms of CPU. Disabling the IPC endpoint with `DOTNET_EnableDiagnostics=0` does not recover that time, so the cost is not the IPC listener itself; it is most likely the larger image and `EventSource` initialization (not profiled further). Process CPU time on Windows has a resolution of 15.6 ms, so only its mean is useful.

### Warnings, verbatim

Neither AOT publish produced any trimming (IL2xxx) or AOT (IL3xxx) warning, with or without `EventSourceSupport=true`. The only diagnostics were these, the same for every publish:

```
warning NU1903: Package 'Microsoft.DotNet.ILCompiler' 11.0.0-rc.1.26425.128 has a known high severity vulnerability, https://github.com/advisories/GHSA-p3jp-9v83-76w9
message NETSDK1057: You are using a preview version of .NET. See: https://aka.ms/dotnet-support-policy
```

NU1903 is an advisory against the RC ILCompiler package, not against the probe code, and should disappear with a serviced SDK. No tool failed to install or run. The only tool failure was the silent wait against the default AOT build described above.

### Recommendation

Gooey's NativeAOT apps should publish with `EventSourceSupport=true` by default. Ship that from a Gooey `.props`/`.targets` file in the package, so an app can opt out with `<EventSourceSupport>false</EventSourceSupport>`. Without it, `dotnet-counters` and `dotnet-trace` cannot attach at all, which breaks ADR-0011's promise of working "without Gooey-specific setup". The price measured here is about 2 MiB of binary size and about 4 to 5 ms of startup, which fits within the 150 ms first-frame budget. The M1 NativeAOT smoke app should be published this way, and CI should assert that `dotnet-counters ps` lists it.

ADR-0011 should replace its open NativeAOT bullet with these limits:

- Out-of-process tools (`dotnet-counters`, `dotnet-trace`, the out-of-process Inspector if it uses EventPipe) require `EventSourceSupport=true`. Without it the process has no diagnostics endpoint, and the tools wait silently instead of reporting an error.
- In-process consumers (`MeterListener`, `ActivityListener`, OpenTelemetry exporters, the Flight Recorder) work without it.
- `ActivitySource` data reaches `dotnet-trace` only through `Microsoft-Diagnostics-DiagnosticSource` with `FilterAndPayloadSpecs=[AS]<SourceName>`, so Gooey's docs should give that provider string.
- `DOTNET_EnableDiagnostics=0` is the run-time off switch for the endpoint. `DOTNET_EnableDiagnostics_IPC=0` was not honored by the NativeAOT runtime on .NET 11 RC 1.
- The `dotnet.jit.*` runtime counters are meaningless under NativeAOT.
- These results are from .NET 11 RC 1 and tools 10.0.750501. Re-run the probe on the .NET 11 GA SDK.
