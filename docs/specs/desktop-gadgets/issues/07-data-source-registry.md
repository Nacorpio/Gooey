# 07: Data source registry with Data Source Risk tiers

Status: ready-for-agent
Type: task
Blocked by: core-framework 02 (Signals)

**What to build:** gadgets read data only through registered data sources, each declaring its Data Source Risk, through one narrow binding interface. The interface is narrow on purpose, so a sandboxed host process can implement it later without changing any gadget (decision 4 of the spec).

- [ ] A data source registry, open to the host and to Extensions, with built-in sources for clock, CPU, GPU, memory, network and battery, plus app Signals exposed by name.
- [ ] Every data source declares its Data Source Risk tier (Public, System, Personal or Outbound) and an XML-documented description; a source without a tier fails to register.
- [ ] Gadgets bind to sources only through one narrow binding interface that delivers values as Signals.
- [ ] System sources sample only while a bound gadget is visible, at a rate the gadget asks for.
- [ ] Tests cover registration, tier enforcement, and a binding receiving updates.
