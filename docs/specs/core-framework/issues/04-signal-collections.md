# 04: Signal Collections report each change

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** an app holds a list in a Signal Collection, and subscribers receive each insert, removal and move as its own change, so a virtualized Chat List later updates only the items that changed instead of scanning the whole list (ADR-0017).

- [x] Inserting, removing, moving and replacing items reports one change each, with the affected index.
- [x] Batched edits report their changes in order.
- [ ] Writes from other threads follow the same queueing rule as ticket 03.
- [x] Reporting a change allocates 0 bytes in steady state.
- [x] Tests cover each kind of change and a batch that mixes them.

## Comments

- API: `Gooey.SignalCollection<T>` (`src/Gooey/SignalCollection.cs`) implements `IReadOnlyList<T>` and has `Add`, `Insert`, `RemoveAt`, `Move(oldIndex, newIndex)`, an indexer setter (Replace), `BeginBatch()` and `Subscribe<TTarget>(target, static (target, change) => ...)`, with weakly held targets like `Signal<T>`. Changes are `CollectionChange<T>` (`src/Gooey/CollectionChange.cs`): a `readonly record struct` with `Kind` (`CollectionChangeKind`: Insert, Remove, Move, Replace), `Index`, `OldIndex` (the source of a Move, otherwise equal to `Index`), `Item` and `OldItem` (the replaced item).
- Each change's indices refer to the list just before that change, so replaying changes in arrival order reproduces the list. Within a batch, subscribers are called after the batch ends, so reading the collection from a callback shows the final state, not the state at that change.
- All changes pass through one private `Report` method, which appends to a reused pending list and drains it unless a batch is open or a drain is already running. An edit a subscriber makes during a drain is reported after the remaining changes. A replacement with an equal item (`EqualityComparer<T>.Default`) and a move to the same index report nothing.
- Every reported edit calls `InvalidationCauseLog.RecordSignalWrite(Id)` at the time of the edit; `Id` comes from `SignalIds`, so collections and Signals share one identifier space.
- Not done: writes from other threads. Ticket 03 had not landed on `spec/core-framework` when this was built, so the collection has no thread check or queue yet. When 03 lands, route the public edit methods (`Insert`, `RemoveAt`, `Move`, the indexer setter) through its queue, so a background write is applied, and reported, at the next drain. Because a queued edit's index is only meaningful against the list at drain time, queue the edit (kind, indices, item) rather than a precomputed change, and validate indices when it is applied.
- Allocation test: `SignalCollectionTests.Steady_state_edits_and_batches_allocate_nothing`, mutation-checked (one `new object()` in `Report` makes it fail).
