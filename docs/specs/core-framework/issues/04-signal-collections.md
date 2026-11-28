# 04: Signal Collections report each change

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** an app holds a list in a Signal Collection, and subscribers receive each insert, removal and move as its own change, so a virtualized Chat List later updates only the items that changed instead of scanning the whole list (ADR-0017).

- [x] Inserting, removing, moving and replacing items reports one change each, with the affected index.
- [x] Batched edits report their changes in order.
- [x] Writes from other threads follow the same queueing rule as ticket 03.
- [x] Reporting a change allocates 0 bytes in steady state.
- [x] Tests cover each kind of change and a batch that mixes them.

## Comments

- API: `Gooey.SignalCollection<T>` (`src/Gooey/SignalCollection.cs`) implements `IReadOnlyList<T>` and has `Add`, `Insert`, `RemoveAt`, `Move(oldIndex, newIndex)`, an indexer setter (Replace), `BeginBatch()` and `Subscribe<TTarget>(target, static (target, change) => ...)`, with weakly held targets like `Signal<T>`. Changes are `CollectionChange<T>` (`src/Gooey/CollectionChange.cs`): a `readonly record struct` with `Kind` (`CollectionChangeKind`: Insert, Remove, Move, Replace), `Index`, `OldIndex` (the source of a Move, otherwise equal to `Index`), `Item` and `OldItem` (the replaced item).
- Each change's indices refer to the list just before that change, so replaying changes in arrival order reproduces the list. Within a batch, subscribers are called after the batch ends, so reading the collection from a callback shows the final state, not the state at that change.
- All changes pass through one private `Report` method, which appends to a reused pending list and drains it unless a batch is open or a drain is already running. An edit a subscriber makes during a drain is reported after the remaining changes. A replacement with an equal item (`EqualityComparer<T>.Default`) and a move to the same index report nothing.
- Every reported edit calls `InvalidationCauseLog.RecordSignalWrite(Id)` at the time of the edit; `Id` comes from `SignalIds`, so collections and Signals share one identifier space.
- Writes from other threads (added after ticket 03 landed): the collection captures `FrameQueue.Current` at construction, like `Signal<T>`. On another thread, `Add`, `Insert`, `RemoveAt`, `Move` and the indexer setter queue a private `QueuedEdit` (kind, index, old index, item) in a reused list under the queue's `Gate`, and register the collection with the Frame Queue once per drain. A negative index throws at once on the calling thread; other index checks wait for the drain. `IQueuedWrite.Apply` swaps two reused lists and applies the edits in order inside one batch through the public methods, so equality checks, Invalidation Causes and reporting are the same as for UI-thread edits. An edit whose index is out of range at the drain is discarded (throwing there would lose the other queued writes of that drain). `Add` queues an append that lands at the end of the list as it is at the drain. `BeginBatch` on another thread returns a no-op batch. Unlike a Signal, edits are not coalesced: every queued edit is applied and reported.
- Tests: `Edits_from_another_thread_are_reported_when_the_frame_queue_is_drained`, `A_queued_edit_whose_index_is_no_longer_valid_is_discarded_when_drained`, `A_queued_edit_with_a_negative_index_throws_on_the_calling_thread`, and `Steady_state_queued_edits_and_drains_allocate_nothing` (one long-lived writer thread, 0 B queued and drained after warm-up).
- Allocation test: `SignalCollectionTests.Steady_state_edits_and_batches_allocate_nothing`, mutation-checked (one `new object()` in `Report` makes it fail).
