# Agent Decision Gate: cheap, gated decisions between an Agent's steps

Status: ready-for-agent

Requested by the author on 2026-11-28 from a discussion of how Jev (System One) could referee an Agent that takes control of a window. It builds on the agents spec (run model, `IAgentRunSource`, Approval Inbox), the system-one spec (the Jev client and its rules), the agent-badge spec (Agent Sessions and confirmation), ADR-0008 (Automation and Agents), ADR-0010 (Commands are Agent tools) and ADR-0021 (the core stays free of AI).

## Problem Statement

When an Agent operates the UI, every step is a chance to do the wrong thing: click the wrong Element, misfire and not notice, keep looping after the goal is met, or barrel into a destructive action. Today the only guard is the executor model reflecting on its own work, which is slow, expensive and famously bad at knowing when to stop. An agent loop that checks every action with a chat-model call costs more in reflection than in work, so apps skip the checks — and the user watches an Agent flail. There is also nowhere to see *why* an Agent did what it did: the decisions between its steps are invisible plumbing.

## Solution

A decision gate: a public Strategy in `Gooey.Agents` that the app's orchestration engine consults at defined points of an Agent Run — before each action, after each action, when deciding whether the goal is met, when an action fails, and when the user interacts with a window the Agent is driving. Each consultation sends a compact state (an Automation Snapshot plus the goal and the proposed action) and receives a typed, scored answer: proceed, wait, reroute, or stop.

The first implementation of the Strategy is the System One client from the system-one spec: Jev answers many small questions per call for a fraction of a cent, so an agent loop can afford to gate every step. Low-confidence answers route into machinery that already exists — the Run moves to waiting-for-confirmation and the question lands in the Approval Inbox. Every gate call is reported as a Span through the existing Run Source, so the Run Timeline and Tool Call Card show not just what the Agent did but what it decided and why.

The executor model still thinks; the gate referees. Apps that want no gating simply never register a gate, and every feature degrades gracefully without a network.

## User Stories

1. As a user of an agent-operated app, I want each of the Agent's actions checked against my goal before it runs, so that a confused Agent is caught before it clicks.
2. As a user, I want a low-confidence action to pause and ask me instead of guessing, so that uncertainty costs a prompt and not a mistake.
3. As a user, I want the Agent to verify after each action that the UI changed as expected, so that a silent misfire is caught immediately instead of compounding.
4. As a user, I want the Agent to stop when the goal is actually met, so that it does not burn tokens looping.
5. As a user, I want the Agent to yield promptly when I start interacting with the window it is driving, so that we never fight over the mouse and keyboard.
6. As a user, I want destructive actions gated separately with a stricter standard, so that close-without-save or delete never rides on a coin flip.
7. As a user, I want to see, for each step, what the gate decided and how confident it was, so that I can tell a careful Agent from a reckless one.
8. As a user, I want a failed action routed to a sensible recovery (retry, re-locate, fall back, escalate) without my help, so that small stumbles self-heal.
9. As a user, I want recovery attempts that keep failing to escalate to me, so that I am the backstop, not an infinite retry loop.
10. As a chat app user, I want gate questions I must answer collected in the same Approval Inbox as tool approvals, so that I answer the Agent's uncertainties in one place.
11. As a user, I want an approval answered anywhere (Badge, inbox, prompt) to be the same item everywhere, so that I never answer twice.
12. As an app developer, I want to register a decision gate as one Strategy, so that adding gating to my engine is one registration, not a change to every call site.
13. As an app developer, I want to choose which decision points my engine consults, so that I can gate only what my app needs.
14. As an app developer, I want to swap the gate's implementation (another decision service, a local heuristic, a no-op), so that I am not locked to one provider.
15. As an app developer, I want gate calls to cost a fraction of a cent each, so that gating every step of every Run is economically sane.
16. As an app developer, I want the gate to degrade to "no gate" when the network is down, so that my app still works offline.
17. As an app developer, I want gate answers delivered as Signals, so that my UI reacts on the next frame and never blocks on a network call.
18. As an app developer, I want confidence thresholds configurable per decision point and per Command Risk, so that a destructive action demands more certainty than a scroll.
19. As an Agent author, I want my Agent's gate decisions recorded as Spans in the run model, so that I can debug why a Run took the path it did.
20. As an Agent author, I want the gate's state to be a compact Automation Snapshot, so that gate calls stay cheap even in deep trees.
21. As an Agent author, I want to read every gate decision through Automation, so that an orchestrating Agent can supervise its sub-Agents' gates.
22. As an operator, I want gate outcomes aggregated per Run (how many gated, how many escalated, how many overrode), so that I can see which Agents need better instructions.
23. As an operator, I want a Run that escalates repeatedly to be flagged in the Run Tree, so that I can spot a struggling Agent early.
24. As a developer, I want a fake gate that plays scripted answers, so that every view and flow is tested deterministically.
25. As a developer, I want gate Spans visible on the Run Timeline as first-class bars, so that timeline and decisions tell one story.
26. As a user, I want the gate's questions and answers excluded from telemetry message text, so that my content stays private (ADR-0011).
27. As a user, I want screenshots sent to the gate only when I opted in, and to a service that anonymizes them, so that visual gating respects the privacy rules.
28. As a contributor, I want the gate to allocate nothing per frame when idle, so that a gated agent loop never costs frames.
29. As a user, I want the Agent Badge to reflect a Run paused by a low-confidence gate exactly as it reflects any waiting Run, so that pausing is visible wherever I look.
30. As an app developer, I want the gate's decision points enumerated as a capability set on the Strategy, so that a gate that cannot, say, judge images is simply not consulted for image questions.

## Implementation Decisions

### Package

- `Gooey.Agents` gains the gate; no new package. The core stays free of AI concepts (ADR-0021): the Strategy's types describe decisions, not models.

### The Strategy

- One public Strategy, `IAgentDecisionGate`, with one method per decision point: before-action, after-action, terminate, recover, yield, and destructive-confirm. Each takes a compact state and returns a typed answer with a confidence.
- The state is an Automation Snapshot (existing glossary term) plus the Run's goal, the proposed or completed action, and the last action's outcome. Nothing else; the 32K state budget of the first implementation bounds it.
- The Strategy declares which decision points it supports, as a capability set. An engine never consults an unsupported point.
- Answers arrive as Signals (ADR-0017): the call runs off the UI thread and the answer applies at the next frame.
- Confidence handling is a reusable policy: act above a threshold, ask the user in between, do nothing below. Thresholds are configurable per decision point and scale with Command Risk (ADR-0010): a destructive-confirm defaults much stricter than a before-action.

### Who consults the gate

- The app's orchestration engine opts in by registering a gate against its Run Source. Gooey never requires a gate; an ungated Run behaves exactly as today.
- Gooey's own Automation Agents, when driving the UI, consult the registered gate at every decision point, so dogfooding is automatic.
- The engine remains the owner of the loop: the gate advises, the engine acts. The gate never invokes Commands itself.

### Reporting and visibility

- Every gate call is a Span of a new kind in the open Span registry (agents spec), carrying the decision point, the question, the answer and the confidence.
- Gate Spans are always recorded and always visible on the Run Timeline and in Run detail, per the author's decision; they are not hidden plumbing.
- A Run detail view surfaces the gate's question and answer alongside the Tool Call Card of the action it gated, so the timeline and the conversation tell one story.
- Aggregates per Run (gated, escalated, overrode counts) roll up like tokens and cost, and a Run that escalates repeatedly is flagged in the Run Tree.

### Low confidence and escalation

- A below-threshold answer moves the Run to the existing waiting state with reason "confirmation", and the question becomes an item in the existing Approval Inbox, showing the action, its Command Risk and the gate's confidence.
- Recovery routing offers the engine a choice among retry, re-locate, fall back and escalate; repeated failures escalate to the user rather than retry forever.
- The agents spec's rule stands unchanged: only the user answers approvals. The gate narrows what reaches the user; it never answers for them.

### First implementation

- The System One client from the system-one spec implements the Strategy: noul questions for before/after/terminate/yield/destructive gates, choice questions for recovery routing, one call batching the step's questions.
- Its rules carry over: keys never ship in apps, sending snapshots or screenshots is opt-in and visible, and every feature works without a network by falling back to "no gate".
- The Strategy is replaceable per ADR-0004: tests use a fake, apps may route to any decision service or a local heuristic.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: Run and Span states, Approval Inbox contents, Commands invoked or withheld, Automation values, allocations and frame times — never the gate's internals.
- **A fake `IAgentDecisionGate`** plays scripted answers (confident, borderline, refusing, offline) through the public Strategy, the same pattern as the fake `IAgentRunSource` in the agents spec.
- **The headless window in `Gooey.Testing`** drives real agent loops against scripted Automation Snapshots, asserting that gated actions fire, pause or reroute.
- **Golden images** of a Run Timeline with gate Spans, a Run detail with a gate decision beside its Tool Call Card, and an Approval Inbox holding a gate escalation, light, dark and high contrast.
- **Automation Tree assertions** for gate Span roles and for the rule that an Agent cannot answer a gate escalation.
- **Scenarios** (ADR-0012): a gated agent loop of 10,000 steps with a gate call per step, asserting 0 bytes allocated per frame while idle and a p99 frame time under 8 ms; and a burst of 1,000 concurrent gated Runs feeding the Timeline.
- **No test-only hooks.**

## Out of Scope

- Choosing or prompting the gate's questions automatically from arbitrary context: the engine composes the state; Gooey defines the decision points.
- A visual editor for confidence policies (the Agent Editor's permissions matrix may grow one later).
- Training, hosting or proxying decision models; the system-one spec's open question about a ready-made proxy stays open there.
- Gating inside Gooey's own non-agent internals (input pipeline, renderer): the gate is for Agent Runs only.
- Image-region (box) questions for locating Parts in screenshots: deferred until the system-one spec settles its image Danger-Zone question.

## Further Notes

- The gate Span kind registers in the open Span registry like any other, so Extensions can add their own decision kinds.
- The Run Replay stage of the agents spec replays gate Spans with the rest of the Run, so "why did it do that" is answerable historically, not only live.
- The yield decision point expects to pair with the collaboration spec's presence model once Agents appear as collaborators with cursors.
- Cost framing from the model roster discussion (2026-11-28): a gate call is roughly $0.00084 against cents for a chat-model reflection, which is what makes per-step gating viable at all.
