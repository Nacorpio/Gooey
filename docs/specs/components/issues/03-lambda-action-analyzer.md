# 03: Analyzer for lambda actions

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** an analyzer in `Gooey.Generators` that warns when an action such as `OnInvoke` gets a lambda that does more than write a Signal local to the Component, so app actions do not become invisible to Agents by accident.

- [ ] A lambda that only writes a Signal local to the Component produces no warning.
- [ ] A lambda that calls a service, writes app state or does anything else produces a warning that suggests a Command.
- [ ] Passing a Command produces no warning.
- [ ] Analyzer tests check diagnostics from source inputs, like the core generator tests.
