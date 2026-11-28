# 05: Data Source bindings

Status: ready-for-agent
Type: task
Blocked by: 01, desktop-gadgets 07 (data source registry)

**What to build:** a document shows live app data through named Data Sources from the registry shared with Gadgets.

- [ ] A Vocabulary lists the Data Sources its documents may bind; the Vocabulary schema names them with their descriptions.
- [ ] A property binds with `{ "bind": "chat.unreadCount" }`, and the bound property follows the Data Source's Signal.
- [ ] Bindings are read-only unless the Data Source is declared writable; a two-way binding to a read-only source is an error.
- [ ] A binding to a Data Source outside the Vocabulary is an error.
- [ ] Data Source Risk is enforced as for Gadgets, through the same narrow binding interface.
- [ ] Updating a bound value allocates 0 bytes per frame.
- [ ] Tests use a fake Data Source through the public registry.
