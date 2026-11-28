# Agent Badge: show what an Agent is doing while it controls the UI

Status: ready-for-agent

Requested by the author on 2026-11-28, and grilled with the author the same day in two rounds; every recommendation was accepted. This rewrite answers the four open questions of the first draft and splits its single ticket.

## Problem Statement

Gooey lets Agents operate an app's UI through the automation API (ADR-0008) and invoke Commands as tools (ADR-0010). A user whose app is being operated by an Agent cannot tell that it is happening, what the Agent intends, what it has done, or how to stop it. Risky Commands need the user's confirmation, but there is no place to ask for it. Without a visible, always-present indicator, users cannot trust Agents with their apps, and an app could let an Agent act without the user knowing.

## Solution

While an Agent controls the UI, Gooey shows an **Agent Badge** at the top end of the window, just below the Title Bar. Collapsed, it shows which Agent is in control, its mission and its progress. Expanded, it lists every planned step with its state, asks for confirmation of risky steps, and offers Pause, Resume and Stop. An outline marks the Element the Agent is acting on. Core automation guarantees that a presenter exists for every Agent Session that acts, so the user always sees an Agent at work unless the app explicitly opts out, and that opt-out is recorded.

## User Stories

### Seeing what an Agent does

1. As an app user, I want to see when an Agent is controlling the app, so that I never mistake its actions for my own or for a bug.
2. As an app user, I want the collapsed badge to show the Agent's name, its mission in one line and its progress, so that I know what it is doing at a glance.
3. As an app user, I want to expand the badge to see the full mission and every planned step with its state (to come, running, waiting for confirmation, done, failed, cancelled), so that I can follow the Agent's work.
4. As an app user, I want an outline on the Element the Agent is acting on, so that I see where it acts, not only what it does.
5. As an app user, I want steps the Agent removed from its plan to stay visible struck through and new steps marked as new, so that I notice when the Agent changes its plan.
6. As an app user, I want to see what a session cost when the provider reports it, so that I know what Agent work costs me.
7. As an app user, I want a short summary when a session ends ("Done · 7 steps", "Stopped at step 3"), so that I know how it ended even if I glanced away.
8. As an app user with several Agents at work, I want one badge that lists each Agent in its own section, so that the corner stays tidy and I see how many Agents are in control.

### Staying in control

9. As an app user, I want to confirm a risky step inside the badge, next to the step, so that I decide with the step's description in front of me.
10. As an app user, I want to approve a moderately risky Command for the rest of the session, so that the Agent does not ask me the same thing twenty times.
11. As an app user, I want every destructive step to ask again, so that I can never approve destruction in bulk.
12. As an app user, I want to pause, resume and stop an Agent from the badge, so that I can take back control at any time.
13. As an app user, I want Shift+Esc to stop the Agent, so that I can stop it instantly from the keyboard.
14. As an app user, I want my own typing or clicking to pause the Agent, so that it never fights me for the UI.
15. As an app user, I want scrolling and reading not to pause the Agent, so that I can watch it work.
16. As an app user, I want the taskbar to show the Agent's progress and flash when a step waits for my confirmation, so that I notice even when the window is minimized.

### Building Agents

17. As an Agent author, I want to begin an Agent Session with a name, a mission and a plan of steps, so that the user sees my intent before I act.
18. As an Agent author, I want each step to name the Command it will invoke where possible, so that the badge shows the Command's description and Command Risk.
19. As an Agent author, I want to change my plan while running, so that my Agent can re-plan after what it observes.
20. As an Agent author, I want a denied step to return a Denied outcome instead of throwing, so that my Agent can re-plan.
21. As an Agent author, I want Stop to cancel my session's cancellation token, so that my pending work ends cleanly.
22. As an Agent author, I want my automation calls to wait while the user has paused me, so that I resume where I left off.
23. As an Agent author, I want to report the session's cost, so that the user sees it in the badge.
24. As an external Agent author using MCP, I want tools to declare my mission, update my plan and report steps, so that users see my intent like an in-process Agent's.
25. As an external Agent author, I want a paused tool call to return a "paused" status after 30 seconds, so that my Agent does not hang.
26. As an app user, I want an external Agent that sends no plan to still appear in the badge with its client's name and its actions as done steps, so that no Agent acts unseen.

### App developers

27. As an app developer, I want the badge as the default presenter of Agent Sessions, so that my app shows Agents correctly with no work.
28. As an app developer, I want to restyle the badge through Tokens, Parts and Style Variants, replace its Visual or move it to another corner, so that it fits my app.
29. As an app developer, I want to replace the whole presenter, so that a game can show Agents its own way.
30. As an app developer, I want starting an acting session with no presenter to fail with a clear error, so that I cannot ship an app where Agents act unseen by accident.
31. As an app developer, I want an explicit setting to hide Agent presence, recorded in the audit trail, so that special cases are possible but never silent.
32. As an app developer, I want to replace the policy that decides which user input pauses an Agent, so that my app can choose stricter or looser rules.
33. As an app developer, I want the badge at the top end below the Title Bar in every Chrome Mode and in fullscreen, so that it never covers the caption buttons and is always visible.
34. As an Arabic or Hebrew user, I want the badge at the top left in right-to-left layouts, so that it follows my reading direction.

### Accessibility and quality

35. As a keyboard user, I want to expand the badge, confirm steps and stop the Agent from the keyboard, so that I am never locked out of control.
36. As a screen reader user, I want the badge, its steps and its confirmations in the Automation Tree, and new confirmations announced, so that I know when an Agent needs me.
37. As an app user with reduced motion, I want the badge and the outline without animation, so that the app respects my setting.
38. As an app developer, I want showing and updating the badge to allocate nothing per frame, so that Agent work does not slow the app.

### Tests

39. As a test author, I want a recording presenter in `Gooey.Testing`, so that UI tests can drive the app through automation without the badge in the way.

## Implementation Decisions

### Agent Sessions in core automation

- An Agent Session is begun through the automation API with the Agent's name, an optional mission and an optional plan of Agent Steps. A step names the Command it will invoke where it can.
- Agent Step states: to come, running, waiting for confirmation, done, failed, cancelled.
- The plan can change at any time. Removed or replaced steps are kept as struck through; added steps are marked new until they run. Every revision is an audit trail entry, and completed steps are audit trail entries too (ADR-0008), so the badge and the audit log never disagree.
- A session can report its cost; the badge shows it when set, formatted for the locale.
- `RunStepAsync` returns a `StepOutcome`: done, failed or denied. Denial is an outcome, not an exception, so the Agent can re-plan.
- Stop cancels the session's `CancellationToken`; pending automation calls throw `OperationCanceledException`, and steps still to come become cancelled.
- Pause lets the running step finish; the Agent's next automation call waits until Resume.

### Presenter guarantee

- Core automation defines a public `IAgentSessionPresenter` Strategy. The Agent Badge in `Gooey.Components` is the default presenter.
- Starting an Agent Session that acts fails with a clear error when no presenter is registered, unless the app explicitly sets Agent presence to hidden in its automation options. Every session that runs hidden is recorded in the audit trail.
- `Gooey.Testing` registers a recording presenter, so UI tests driven through automation run without the badge; tests of the badge use the real one.

### The badge

- A normal Component with Parts (Root, Agent, Mission, Step List, Step, Progress, Confirmation, Controls) and Style Variants, styled by Tokens (ADR-0014), meeting the components spec's done-checklist.
- An Overlay (ADR-0022) that stays above popups.
- Position: a Token for the corner, by default the top end, so top left in right-to-left layouts. It sits below the Title Bar in every Chrome Mode (in the client area's top in Native mode, below the app-drawn Title Bar in Extended and Custom modes, ADR-0015), and stays visible in fullscreen.
- One badge per window. With several Agents it shows "2 Agents" and the running step when collapsed, and one section per Agent when expanded.
- When a session ends, it shows a summary for 5 seconds, longer while hovered or focused, then hides. Past sessions are for an audit trail viewer outside this spec.
- It updates only when a session changes (ADR-0005); expanding and collapsing are Animations (ADR-0009) that reduced motion shortens.
- It uses Button and Progress Bar from components Wave 1 and needs no Wave 3 Component.

### Confirmation

- A step whose Command Risk is above safe waits for confirmation inside the badge, next to the step, with Approve, Deny, and Approve for this session for the same Command. Approve for this session is never offered for a destructive Command.
- There is no timeout; the Agent may cancel a waiting step.
- The confirmation hook of ai-providers 06 and the safety gate of system-one (a low probability moves a step to waiting for confirmation) both lead to this confirmation.
- Screen readers announce a new confirmation.

### Pause, Resume and Stop

- `agent.pause`, `agent.resume` and `agent.stop` are Commands, offered as buttons in the expanded badge. Stop has a default Key Binding, Shift+Esc, which users can change.
- A replaceable Strategy decides which user input pauses an Agent. By default, input that changes something (typing, invoking a Command, changing a value) pauses it and the badge offers Resume; scrolling, hovering and focusing do not.

### Target outline

- While a step runs, an outline drawn in an Overlay marks the Element the Agent acts on. Its color is a Token; reduced motion removes its animation but keeps the outline.

### External Agents over MCP

- Gooey's MCP server (ADR-0010) offers tools to begin a session with a mission and plan, update the plan, and mark steps running or done.
- A tool call made while the session is paused returns a "paused" status after 30 seconds, and the Agent can call again.
- An external Agent that sends no plan still gets a section in the badge, named after its MCP client, with each audit trail action shown as a done step.

### Taskbar

- The badge drives taskbar progress through desktop-integration, and flashes the taskbar button while a step waits for confirmation. Neither carries message text (ADR-0011). Operating system notifications for waiting confirmations come when desktop-integration tickets its notifications.

### Glossary

- `CONTEXT.md` gains Agent Session and Agent Step.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, Agent or app can observe**: the badge's drawn output and Automation Tree, step outcomes, cancellation, audit trail entries, allocations. It never reaches into the session's internal state.
- **The headless window in `Gooey.Testing` is the main seam.** An in-process Agent Session drives the real badge; tests send Input Events, invoke Commands and step the Animation Clock, then assert on the Automation Tree, golden images and the Frame Timeline.
- **The recording presenter** tests session rules without the badge: the error without a presenter, the recorded opt-out, plan revisions, outcomes, pause and cancellation.
- **A fake MCP client** tests the MCP tools, the paused status and the fallback for Agents without a plan.
- **A fake taskbar service** tests progress and flashing.
- **Scenario** (ADR-0012): a session with 50 steps updating while the user scrolls a Chat List, at 0 bytes allocated per frame.
- **Prior art**: the core spec's headless window and automation tests; the components spec's golden-image grid.

## Out of Scope

- An audit trail viewer for past sessions.
- Operating system notifications for waiting confirmations, until desktop-integration tickets them.
- Deciding which Agents may act on which subtrees: the permission boundary of core M7.
- How an Agent plans: the badge shows plans, it does not make them.

## Further Notes

- The Agents spec (`docs/specs/agents/spec.md`) treats an Agent Session as one kind of Agent Run: the badge reads its run model (agents 10), and an approval answered here or in the Approval Inbox is the same item. The badge's behavior does not change.
- The first draft's open questions are answered: Pause and Stop are offered (as Commands), plans may change (shown struck through and new), several Agents share one badge, and external Agents describe themselves through MCP tools or fall back to the audit trail.
- `docs/humans/08-automation-and-agents.md` is updated with Pause, Stop, confirmation and the presenter guarantee in the same change as the first badge code.
