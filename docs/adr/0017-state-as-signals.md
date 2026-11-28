---
status: accepted
---

# App state reaches the UI through Signals

App state is held in Signals: when a Signal changes, only the Elements that read it update. Bindings between Signals and Element properties are produced by source generators, without reflection. React's model of re-running a render function and diffing the old and new trees was rejected because it allocates a new tree on every update (ADR-0005). Classic MVVM with `INotifyPropertyChanged` was rejected as the core model because its bindings rely on reflection, which conflicts with NativeAOT; an MVVM adapter can be offered later as an Extension.

## Rules

- **Writes from any thread.** A Signal can be written from any thread; writes from other threads are queued and applied at the next frame (ADR-0007), so a task that streams a model response simply sets a Signal. Reads happen on the UI thread.
- **Signal Collections** report each insert, removal and move individually, so a virtualized Chat List updates only the items that changed instead of scanning the whole list.
- **Every Signal write is an Invalidation Cause** (ADR-0011): the Inspector can show which Signal made an Element update.

## Consequences

- One streamed token updates one text Element: no tree is rebuilt and nothing is diffed.
- Signals are the natural place for Agents to observe changes (ADR-0008).
