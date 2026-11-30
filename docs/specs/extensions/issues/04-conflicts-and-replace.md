# 04: Conflicts and explicit Replace

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** registering the same name twice is an error, and overriding on purpose is an explicit call.

- [ ] Two Extensions that register the same Command id make `Build()` fail with a message that names the id and both Extensions.
- [ ] The same holds for Key Bindings that bind the same gesture in the same scope.
- [ ] `Replace(...)` on a registry overrides an existing entry on purpose; replacing an entry that does not exist is an error.
- [ ] A replaced Command keeps its id, and invoking it runs the replacement in the headless window.
