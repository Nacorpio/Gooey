# 02: Extension Ids qualify Commands and Key Bindings

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework 08 (Key Bindings as data)

**What to build:** every Extension has a stable Extension Id, and the Commands and Key Bindings it contributes are qualified with it, so names from different packages never clash.

- [ ] An Extension declares its Extension Id once; the generator reports a diagnostic when it is missing or not a valid identifier.
- [ ] A Command `convert` from the Extension `unitsnet` is registered and invoked as `unitsnet.convert`.
- [ ] `ExtensionContext` exposes the Key Binding registry, and an Extension's Key Bindings refer to its qualified Command ids.
- [ ] Built-in names stay unqualified.
- [ ] The Command parameter schema shows the qualified id (core ticket 07).
