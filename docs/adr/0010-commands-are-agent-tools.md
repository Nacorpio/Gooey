---
status: proposed
---

# Commands are agent tools

Every Command carries the metadata an LLM needs to call it as a tool: a name, a description, typed parameters and a Command Risk. A Command is declared as a record with XML documentation, and a source generator turns it into a JSON schema for its parameters, a handler binding without reflection (so it works under NativeAOT), and an entry in the Command registry. Key Bindings, menus, the command palette, tests and agents all use that one registry, so a feature reachable from the keyboard is automatically reachable for agents. A separate agent API with its own action list was rejected: it would drift from what users can do and double the work for every feature.

```csharp
/// <summary>Sends the draft in the composer to the current conversation.</summary>
/// <param name="Text">The text to send. When empty, the composer's current draft is sent.</param>
[Command("message.send", Risk = CommandRisk.Destructive)]
public sealed partial record SendMessage(string? Text = null);
```

## Transport

- **In process**: an agent built into the app calls the automation API directly. This is the default and the fastest path.
- **Model Context Protocol (opt-in)**: an app can expose its Automation Tree and Commands as an MCP server, so external agents can operate any Gooey app without app-specific integration. It is off by default and limited by the same permission boundary as in-process agents (ADR-0008).

## Consequences

- XML documentation on a Command is part of its contract: the summary is the tool description an LLM reads, so vague docs make agents worse.
- Renaming a Command breaks saved Key Bindings and agent prompts. Command names are stable identifiers and need a deprecation path.
- Command Risk is declared by the Command's author and cannot be inferred, so it has no default: the source generator reports an error for a Command without one. Declaring the safe level is an explicit statement that is visible in review.
