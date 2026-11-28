# Agents: tool calls, approvals and orchestration views

Status: ready-for-agent

Requested by the author on 2026-11-28 ("I would like to add controls related to agent orchestration") and grilled the same day in three rounds; every recommendation was accepted. This is category 17 of the Component categories in the components spec's Further Notes, renamed from "AI and Agent UI" to "Agents"; it absorbs that category's three starred cards. It builds on the components spec, the data-views spec (Tree Grid), the alerts-and-feedback spec (Notification Center), the agent-badge spec (Agent Sessions and confirmation), the ai-providers spec, ADR-0008 (Automation and Agents) and ADR-0010 (Commands are Agent tools).

## Problem Statement

Gooey is built for chat and agentic apps, but it can show only one thing about Agents: the Agent Badge, which tells the user that one Agent is operating the UI. Apps that run many Agents at once, such as a coding assistant with sub-agents, a research pipeline or a support bot fleet, have nothing to show what runs where, what each Agent is waiting for, what it costs or how to stop it. Every such app would build its own run tree, trace view and approval queue, and each would decide differently who may approve a risky tool call. With hundreds of Agents and millions of events, a naive view also drops frames, which hides exactly the moment the user needs to step in.

## Solution

A `Gooey.Agents` package with Components for watching and steering Agents, from one tool call up to a fleet:

- **Cards** for one conversation: Tool Call Card, Approval Prompt, Proposed Changes Card.
- **Orchestration views** over many Agents: Run Tree, Run Timeline, Run Controls, Approval Inbox, then Agent Roster, Task Board, Usage Meters, Tool Permission Matrix, Agent Editor, Message Flow, Artifacts Panel, Run Replay and Compare, Checkpoint Tree and Workflow Graph.

Gooey owns the views and a run model; the app owns the orchestration engine. An app adapts its engine (Microsoft Agent Framework, Semantic Kernel, the Claude Agent SDK or its own) through a public `IAgentRunSource` Strategy. An optional `Gooey.Agents.Ai` adapter connects the provider layer of `Gooey.Ai`. Gooey's own Automation Agents use the same run model, so the Agent Badge becomes one view over it.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Cards and the run core | components Waves 1 and 3, data-views Stage 3 (Tree Grid), agent-badge tickets, core M7 (Automation) | The run model and `IAgentRunSource`, Tool Call Card, Approval Prompt, Proposed Changes Card, Run Tree, Run Timeline, Run Controls, Approval Inbox, the Agent Badge on the run model |
| 2. Fleet | Stage 1 | Agent Roster, Task Board, Usage Meters, Tool Permission Matrix |
| 3. Authoring and flow | Stage 2 | Agent Editor, Message Flow, Artifacts Panel |
| 4. History and design | Stage 3, Node Graph Editor (category 13) | Run Replay and Compare, Checkpoint Tree, Workflow Graph |

Tickets are written for Stage 1 only.

## User Stories

### Cards

1. As a chat app user, I want each tool call shown as a card with the tool's name, its arguments, its state and its result, collapsed by default, so that I can see what the Agent did without reading JSON.
2. As a user, I want to approve or deny a risky action in a prompt that shows its Command Risk and arguments, so that I decide with the facts in front of me.
3. As a user, I want proposed changes shown as a diff that I can accept or reject part by part, so that I keep the good parts of an Agent's work.

### Watching many Agents

4. As a user of a multi-agent app, I want a tree of the orchestrator and its sub-agents with their state, duration, tokens and cost, so that I see the whole job at a glance.
5. As a user, I want totals rolled up to each parent, so that I know what a branch of work costs.
6. As a user, I want a timeline with one lane per Agent and every model call, tool call and handoff as a bar, so that I see what ran in parallel and what waited.
7. As a user, I want to zoom and pan the timeline and have it follow the live edge, so that I can inspect history and still watch new work.
8. As a user, I want a minimap of the whole run, so that I can jump to any part of a long run.
9. As a user, I want to select a bar and see its detail as a Tool Call Card, so that the timeline and the conversation tell one story.
10. As a user, I want to see why a waiting Run waits (an approval, my input or a rate limit), so that I know whether I am the one blocking it.

### Steering

11. As a user, I want to pause, resume, stop, retry from a step and fork a Run, so that I can correct an Agent without starting over.
12. As a user, I want to set how many Agents run at once, so that I control load and cost.
13. As a user, I want to be asked before stopping a Run that has sub-runs, or all Runs, so that one click does not throw away a long job.
14. As a user, I want every pending approval from every Agent in one inbox, with keyboard shortcuts, so that I can clear them quickly.
15. As a user, I want to approve several low-risk items at once but high-risk items only one at a time, so that speed never costs safety.
16. As a user, I want to be told about new approvals when the app is in the background, so that Agents do not wait on me unnoticed.
17. As a user, I want an approval answered in the Agent Badge to disappear from the inbox and the other way round, so that I never answer twice.

### Fleet, authoring and history (later stages)

18. As an operator, I want a roster of Agents as cards or a board grouped by state, so that I can watch a fleet.
19. As an operator, I want a task board of queued, running, blocked and done tasks with priority, retry and cancel, so that I can manage the work.
20. As an operator, I want token, cost and rate-limit meters per Agent, Run and provider, with caps and warnings, so that spending never surprises me.
21. As an app developer, I want a matrix of Agents against tools with allow, ask or deny, defaulting from Command Risk, so that permissions are visible and editable.
22. As an app developer, I want an Agent editor for the model, the tools (chosen from Commands), the instructions and the permissions, so that users can configure Agents without code.
23. As a user, I want a live sequence diagram of messages and handoffs between Agents, so that I see who talks to whom.
24. As a user, I want a panel of the files and outputs the Agents produced, so that I can find the results.
25. As a developer, I want to replay a finished Run step by step and compare two Runs, so that I can debug Agent behavior.
26. As a developer, I want a tree of a Run's checkpoints and forks, so that I can go back to any branch.
27. As a developer, I want to design a workflow as a graph and see the live Run drawn over it, so that design and execution share one picture.

### Agents, contributors and performance

28. As an Agent author, I want to read every view through Automation and to pause, stop and retry my own sub-runs, so that an orchestrating Agent can manage its children.
29. As a user, I want only myself to answer approvals, grant permissions, raise budget caps and stop Runs that are not an Agent's own, so that no Agent approves itself.
30. As a contributor, I want a fake run source that plays scripted event streams, so that every view is tested deterministically.
31. As an app developer, I want 1,000 concurrent Agents and 1,000,000 Spans shown while 10,000 events arrive per second, at 0 bytes allocated per frame, so that the views stay smooth when the user most needs them.

## Implementation Decisions

### Packages

- `Gooey.Agents`: the run model, `IAgentRunSource` and every Component in this spec. It depends on `Gooey.Components` and `Gooey.Chat`. The core stays free of AI concepts (ADR-0021).
- `Gooey.Agents.Ai`: an optional adapter that reports `Gooey.Ai` provider calls, usage and cost as Spans.
- No orchestration engine. The app's engine reports to the views through `IAgentRunSource`.

### Run model

- An **Agent Run** has an ID, a parent Run, an Agent, a state, start and end times, tokens and cost. Tokens, cost and duration roll up to the ancestors.
- Run states: queued, running, waiting, paused, succeeded, failed, cancelled. A waiting Run states its reason: an approval, user input or a rate limit.
- A **Span** is one unit of work inside a Run: a model call, a tool call, a handoff, a wait, or a custom kind.
- Span kinds come from an open registry, like Presence statuses: each declares a name (public contract, ADR-0023), an icon, a color Token and its Automation text. Apps and Extensions register their own.
- Storage is struct-of-arrays (ADR-0003). After warm-up, applying an event allocates nothing.
- An Agent Session (`docs/specs/agent-badge/spec.md`) is an Agent Run whose Agent operates the UI; its Agent Steps are the plan, and its Spans are what ran.

### Run source and ingestion

- `IAgentRunSource` is a public Strategy. It pushes events into a channel from any thread; Gooey applies them in one batch per frame, so many events in one frame cost one update.
- The source declares capability flags (pause, resume, stop, retry, fork, concurrency). A control the source does not support is hidden, not disabled.
- History is windowed like the Chat List's `IMessageSource` (`docs/specs/chat-list/spec.md`): old Spans are paged in when a view scrolls to them, so a Run with 1,000,000 Spans is never fully in memory.

### Cards

- **Tool Call Card**: the tool's name and icon, its arguments as a formatted list, its state, its duration and its result. Collapsed by default; large results are truncated with "show more". It works inside the Chat List and alone.
- **Approval Prompt**: the action, its Command Risk, its arguments, and Approve, Deny, and Approve for this Run. Approve for this Run is never offered for a destructive Command, the same rule as the Agent Badge.
- **Proposed Changes Card**: a diff of what the Agent proposes, with accept and reject for each part and for all. It uses the Diff Viewer of the Code and text views category when that exists, and a plain text diff before.

### Run Tree

- A Tree Grid preset (`docs/specs/data-views/spec.md`) with columns for state, Agent, duration, tokens and cost, all rolled up to parents.
- Filtering by state, and an option to auto-expand running Runs.
- Selecting a Run scrolls the Run Timeline to it.

### Run Timeline

- One lane per Agent; Spans are bars, nested under their parent Span.
- Zoom and pan; Ctrl + mouse wheel zooms the timeline, using the UI Scale opt-out (`docs/specs/ui-scale/spec.md`).
- A live-edge follow mode, like the Chat List's Scroll Anchor: it follows new work until the user pans away, and a button returns to the live edge.
- When zoomed out, Spans narrower than one pixel merge into density bars, so the cost of drawing depends on the view's pixel width, not on the Span count.
- A minimap of the whole Run.
- Selecting a Span opens its detail as a Tool Call Card.

### Run Controls

- Commands: `agent.run.pause`, `agent.run.resume`, `agent.run.stop`, `agent.run.retry`, `agent.run.fork` and `agent.run.setConcurrency`.
- Stopping a Run with descendants, or stopping all Runs, asks for confirmation.

### Approval Inbox

- Pending approvals from every Run, grouped by Run. Each shows its Command Risk, its arguments, and a Proposed Changes Card when there is a diff.
- Keyboard: A approves, D denies, arrow keys move between items.
- Batch approval is offered only for low-risk items; high-risk items are always approved one at a time.
- An approval may carry a timeout with a default answer, but only when its source declares one; the default is never "approve" for a high-risk item. Agent Session confirmations keep the Agent Badge's rule of no timeout.
- New approvals are announced politely and shown as a Taskbar badge in Stage 1, and through the Notification Center (`docs/specs/alerts-and-feedback/spec.md`) once it exists.
- An approval answered in the Agent Badge or in the inbox is the same item, and both update.

### Agent Badge

- The Agent Badge reads the same run model. Its behavior does not change; its source of truth does.

### Who may act

- Every view is readable through Automation (ADR-0008).
- An Agent may pause, resume, stop and retry its own descendant Runs.
- Only the user may answer approvals, grant tool permissions, raise budget caps and stop Runs that are not the acting Agent's descendants. This is the same rule as the Message Box's Command Risk confirmations.

### Later stages

- **Agent Roster**: Agent cards (state, current task, model, cost) as a grid or a board grouped by state.
- **Task Board**: queued, running, blocked and done tasks with priority, assignment, retry and cancel, built on the Kanban Board of category 18 (`docs/specs/collections-and-boards/spec.md`, Stage 2).
- **Usage Meters**: tokens, cost and rate limits per Agent, Run and provider, with caps and warnings.
- **Tool Permission Matrix**: Agents against tools, with allow, ask or deny, defaulting from Command Risk.
- **Agent Editor**: model, tools chosen from Commands (ADR-0010), instructions and permissions.
- **Message Flow**: messages and handoffs between Agents as a live sequence diagram.
- **Artifacts Panel**: files and outputs produced by Agents.
- **Run Replay and Compare**: step through a recorded Run, and compare two Runs side by side.
- **Checkpoint Tree**: the branches of a Run from forks and retries.
- **Workflow Graph**: a design-time graph of Agents, tools and handoffs on the Node Graph Editor, with the live Run drawn over it.

### Glossary

- `CONTEXT.md` gains an Agents section with Agent Run, Span, Run Source, Tool Call Card, Approval Prompt, Approval Inbox, Run Tree and Run Timeline. The Agent Session entry no longer lists "Agent run" as a term to avoid, and says that an Agent Session is one kind of Agent Run.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: drawn pixels, Run and Span states, Commands, Automation values, allocations and frame times.
- **The headless window in `Gooey.Testing`** with the recording backend is the main seam.
- **A fake `IAgentRunSource`**, supplied through the public Strategy, plays scripted event streams, including bursts, out-of-order end events and Runs that fail mid-way.
- **Recorded Runs** are saved as replay files; the same files feed Run Replay in Stage 4.
- **The Animation Clock is stepped by hand** for the live-edge follow and expand Animations.
- **Golden images** (WARP) of every card state, the Run Tree, the Run Timeline zoomed in and out, the Approval Inbox, light, dark and high contrast, each Density, and right-to-left.
- **Automation Tree assertions** for roles, states, and for the rule that an Agent cannot answer an approval.
- **Scenarios** (ADR-0012): 1,000 concurrent Agents, a Run Timeline of 1,000,000 Spans, and 10,000 events per second, each at 0 bytes allocated per frame and a p99 frame time under 8 ms.
- **No test-only hooks.**

## Out of Scope

- An orchestration engine, planners or schedulers for Agents.
- Reasoning Disclosure, Citation Chips, Model Picker and Token Usage Meter as conversation cards: not starred.
- Storing Runs: the app's, through its run source.
- Billing and invoices beyond the cost a source reports.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 to 4 are ticketed when they become next.
- The Run Tree waits on the Tree Grid in data-views Stage 3; the other Stage 1 views do not.
- Every view in this spec works as a tool pane of a Dock Layout (`docs/specs/layout-and-docking/spec.md`).
- The Element Reviewer's Agent Pre-review Card follows the Proposed Changes Card pattern (`docs/specs/review-and-inspection/spec.md`, Stage 5).
- The Workflow Graph builds on the Node Graph Editor and the Message Flow can use the Diagram Surface (`docs/specs/viewers-and-canvas/spec.md`, Stages 3 and 4).
- The Tool Call Card's "show more" for large results is Expandable Text (`docs/specs/text-display-helpers/spec.md`).
- The Tool Call Card's state draws with the Status Indicator (`docs/specs/monitoring-and-live-status/spec.md`, Stage 3).
- Agents appear as collaborators with an Agent badge, their own cursor and labeled comments (`docs/specs/collaboration/spec.md`).
- The Run Timeline moves onto the shared Time Axis of `docs/specs/planning-and-scheduling/spec.md`.
