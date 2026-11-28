# 08 Automation and Agents

Gooey targets agentic applications, where an AI Agent operates the app's own UI. So automation is a public, in-process API, not a test-only feature (ADR-0008).

## One tree, three readers

```mermaid
flowchart TB
    Behaviors["Behaviors<br/>emit role, name, state, Commands"] --> Tree["Automation Tree"]
    Tree --> Reader["Screen readers<br/>(UIA, NSAccessibility, AT-SPI adapters)"]
    Tree --> Tests["UI tests"]
    Tree --> Agents["Agents<br/>in process, or through MCP"]
    Agents -- "invoke Command, set value" --> Gate{"Command Risk<br/>above safe?"}
    Gate -- yes --> Confirm["Ask the user"]
    Gate -- no --> Run["Same Interceptors and Behaviors<br/>as user input"]
    Confirm --> Run
    Run --> Audit["Audit trail"]
```

An Agent acts through Commands and values, never through simulated mouse coordinates, so automation keeps working after a restyle or a layout change.

## The four operations

| Operation | Example |
| --- | --- |
| Discover | Find the Element with role `textbox` named "Message"; take an Automation Snapshot of the Chat List |
| Act | Invoke `message.send`; set the composer's value; scroll message 4,512 into view |
| Observe | Wait until the reply's Signal stops changing |
| Ask permission | `message.delete` is destructive, so the user confirms first |

```csharp
// Planned API.
var composer = automation.Find(role: Role.TextBox, name: "Message");
await composer.SetValueAsync("Summarize the thread");
await automation.InvokeAsync(Commands.Message.Send);
var snapshot = automation.Snapshot(chatList, maxTokens: 2000);
```

## The Agent Badge: the user always sees what an Agent is doing

While an Agent controls the UI, an expandable **Agent Badge** sits in the top-right corner of the window, below the Title Bar. Collapsed, it shows the Agent's mission and its progress. Expanded, it lists every planned step and its state, and it is where the user confirms risky steps. The spec is in `docs/specs/agent-badge/spec.md`.

```text
                                        ┌──────────────────────────────────────┐
  collapsed                             │ ● Research assistant · step 2 of 3 ▾ │
                                        └──────────────────────────────────────┘
                                        ┌──────────────────────────────────────┐
  expanded                              │ ● Research assistant               ▴ │
                                        │ Summarize the last 50 messages and   │
                                        │ send the summary to #team            │
                                        │ ✓ Scroll to the first unread message │
                                        │ ▶ Read the 50 messages               │
                                        │ ? Send the summary to #team          │
                                        │   [Confirm]  [Skip]   (destructive)  │
                                        └──────────────────────────────────────┘
```

```mermaid
stateDiagram-v2
    [*] --> ToCome
    ToCome --> Running: Agent starts the step
    Running --> Done: the step succeeded
    Running --> Failed: the step failed
    ToCome --> WaitingForConfirmation: Command Risk above safe
    WaitingForConfirmation --> Running: the user confirms
    WaitingForConfirmation --> Skipped: the user declines
    Done --> [*]
    Failed --> [*]
    Skipped --> [*]
```

## UI Documents: Agents that build UI

An LLM builds or changes UI as a **UI Document**, a JSON tree of registered Components checked against a generated schema (ADR-0013). It edits the UI with **UI Patches**, so focus, selection and scroll position survive.

```json
{
  "component": "Card",
  "props": { "variant": "elevated" },
  "slots": {
    "content": [
      { "component": "Text", "props": { "value": "Deploy finished" } },
      { "component": "Button", "props": { "label": "Open logs", "command": "logs.open" } }
    ]
  }
}
```

A UI Document is data, never code: it cannot contain expressions or type names outside the registry, and the app decides which Components an LLM may use.
