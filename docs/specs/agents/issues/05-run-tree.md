# 05: Run Tree

Status: ready-for-agent
Type: task
Blocked by: 01, and data-views Stage 3 (Tree Grid), not yet ticketed

**What to build:** a user sees the orchestrator and its sub-agents as a tree with live state and rolled-up totals.

- [ ] A Tree Grid preset with columns for state, Agent, duration, tokens and cost, rolled up to parents.
- [ ] Filtering by state, and an option to auto-expand running Runs.
- [ ] Selecting a Run raises an event that the Run Timeline uses to scroll to it.
- [ ] Updates arrive in one batch per frame and redraw only changed rows.
