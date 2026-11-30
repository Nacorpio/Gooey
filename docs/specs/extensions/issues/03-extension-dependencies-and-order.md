# 03: Extension dependencies and registration order

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an Extension declares the Extensions it builds on, and they are registered for it, once each and before it.

- [ ] `[DependsOn(typeof(B))]` on Extension A makes A's generated `Register` add B first.
- [ ] Adding an Extension that is already added does nothing, whether the app or another Extension added it.
- [ ] Registration order is the order of `AddExtension` calls, with each Extension's dependencies placed before it; a test with a diamond of four Extensions asserts the order.
- [ ] A dependency cycle is a build error from an analyzer that names the Extensions in the cycle.
