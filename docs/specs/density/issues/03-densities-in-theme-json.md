# 03: Densities defined in Theme JSON

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a Theme's JSON defines Densities, and they load at runtime, even in a NativeAOT app, so a Theme author adds a Density without writing code (ADR-0006, ADR-0014).

- [ ] A Theme's JSON can contain a list of Densities with name, display name, base, scale and overrides, as in the spec's JSON example.
- [ ] Densities loaded from JSON are validated and registered exactly like Densities registered in code.
- [ ] Loading uses `System.Text.Json` source generation and works under NativeAOT, checked in the smoke app.
- [ ] Invalid JSON entries are reported by name and skipped, without failing the rest of the Theme.
