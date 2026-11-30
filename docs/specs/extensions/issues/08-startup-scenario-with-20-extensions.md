# 08: Startup Scenario with 20 Extensions

Status: ready-for-agent
Type: task
Blocked by: 03, 06, core-framework 14 (cold-start budget in CI)

**What to build:** a Scenario that proves Extensions cost no startup time (ADR-0012).

- [ ] A Scenario composes an app of 20 generated fake Extensions, each with Commands and Key Bindings, some with dependencies and options.
- [ ] Its cold start stays within the budget of core ticket 14, compared with the same app without Extensions.
- [ ] A test asserts that `Register` creates no costly objects: contributions built through lazy factories are not created until first use.
- [ ] The Scenario runs in CI under NativeAOT.
