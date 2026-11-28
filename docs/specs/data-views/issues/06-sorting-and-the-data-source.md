# 06: Sorting and the data source

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** users sort by one or several columns in their language's order, a million rows sort without freezing the window, and remote data sorts on the app's server.

- [ ] Clicking a header sorts by it; Shift+click adds it to a multi-column sort; indicators show direction and order.
- [ ] Comparers are culture-aware by default and replaceable Strategies per column.
- [ ] `IDataGridSource` is a public Strategy. The in-memory source sorts an array of row indices on a worker thread and swaps it in with one Signal write; the app's records never move.
- [ ] A remote source sorts and pages on the app's side; loading and error rows show while pages load or fail.
- [ ] Tests use a fake data source that simulates slow pages, errors and remote sorting, and check culture-aware order.
