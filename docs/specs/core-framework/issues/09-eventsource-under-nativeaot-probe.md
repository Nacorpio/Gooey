# 09: Probe EventSource and EventPipe under NativeAOT

Status: ready-for-agent
Type: research
Blocked by: None (can start immediately)

**What to build:** an answer to the question ADR-0011 leaves open: can the standard .NET diagnostics tools read a NativeAOT app on .NET 11, and with which publish settings? Gooey's observability depends on `dotnet-counters`, `dotnet-trace` and OpenTelemetry working without Gooey-specific setup.

- [ ] A throwaway console app outside the repo, published with NativeAOT on .NET 11, emits a counter through `System.Diagnostics.Metrics`, an `ActivitySource` trace and an `EventSource` event.
- [ ] Record under `## Answer`: whether `dotnet-counters` and `dotnet-trace` see each one, the publish settings needed, their cost in binary size and startup time, and every warning verbatim.
- [ ] End with a recommendation for the publish settings Gooey apps should use, and for any limits ADR-0011 must state.
