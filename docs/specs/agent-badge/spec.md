# Agent Badge: show what an Agent is doing while it controls the UI

Requested by the author on 2026-11-28.

## What

While an Agent controls the app's UI through the automation API (ADR-0008), Gooey shows an **Agent Badge** in the top-right corner of the window, just below the Title Bar so it never covers the caption buttons (ADR-0015).

- **Collapsed**, the badge shows that an Agent is in control, the Agent's name and its mission in one line, and progress (for example "step 3 of 7").
- **Expanded**, it shows the mission in full and every step the Agent plans to take, each marked as done, running, waiting for confirmation, failed or still to come.

## How it fits the existing design

- **Data comes from the Agent session.** An Agent declares a mission and a plan of steps when it starts, and updates the plan as it goes. A step names the Command it will invoke where it can, so the badge can show the Command's description and Command Risk (ADR-0010).
- **It reuses the audit trail.** Completed steps are the audit trail entries of ADR-0008, so the badge and the audit log never disagree.
- **Confirmation lives here.** A step whose Command Risk is above safe waits for the user's confirmation (ADR-0008); the expanded badge is where that confirmation is asked, next to the step.
- **It is an Overlay** (ADR-0022), drawn inside the window, and it stays visible above popups.
- **It is a normal Component** with Parts (Root, Mission, Step List, Step, Progress) and Style Variants, styled by Tokens so Themes restyle it (ADR-0014). Its Behaviors handle expand and collapse with mouse and keyboard, and it appears in the Automation Tree for screen readers.
- **Extensible.** An app can restyle it, replace its Visual, move it to another corner, or replace the whole Component, but it cannot hide it while an Agent is in control without opting out explicitly, because the user must always know when an Agent is acting.
- **No per-frame cost.** It updates only when the plan or a step changes (ADR-0005); its expand and collapse are Animations (ADR-0009).

## Planned API sketch

```csharp
// Planned API.
await using var session = automation.BeginAgentSession(new AgentInfo("Research assistant"))
    .WithMission("Summarize the last 50 messages and send the summary to #team")
    .WithPlan(
        AgentStep.Invoke(Commands.Chat.ScrollToMessage, "Scroll to the first unread message"),
        AgentStep.Describe("Read the 50 messages"),
        AgentStep.Invoke(Commands.Message.Send, "Send the summary to #team"));

await session.RunStepAsync(0, () => automation.InvokeAsync(Commands.Chat.ScrollToMessage, new(firstUnread)));
```

## Open questions

- Should the expanded badge offer Pause and Stop buttons that end the Agent session? (Suggested: yes; Stop is a Command, `agent.stop`, so a Key Binding can also stop an Agent.)
- Can an Agent change its plan while running, and how is a changed plan shown (struck-through and added steps)?
- With several Agents in one window, is there one badge per Agent or one badge with a list?
- What does an external Agent connected through MCP (ADR-0010) send to describe its mission and plan?
