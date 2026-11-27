---
status: proposed
---

# Public automation API built on Behavior semantics

The Automation Tree is a public, in-process API, not only a bridge to the platform's accessibility API (UIA, NSAccessibility, AT-SPI). Behaviors already emit each Element's role, name, state and Commands (ADR-0004), so the same data can drive screen readers, UI tests and AI agents that operate the app. Agents and tests act through Commands and Behaviors ("invoke Message.Send", "set this text field's value"), not through simulated mouse coordinates, so automation survives restyling and layout changes. Gooey targets agentic applications, where an agent operating the app's own UI is a primary use, so this cannot be added later as a test-only feature.

## The four operations

- **Discover**: query the Automation Tree by role, name or stable ID, and take an Automation Snapshot of a subtree as compact text that fits an LLM's context.
- **Act**: invoke a Command, set a value, focus, select, or scroll an Element into view.
- **Observe**: subscribe to changes, or wait until a condition holds, so an agent knows when its action took effect.
- **Ask permission**: a Command whose Command Risk is above safe requires the user's confirmation before an agent can run it.

## Rules

- **One thread rule.** Calls from agents on any thread are queued and applied at a frame boundary (ADR-0007), never in the middle of layout or drawing.
- **Stable IDs.** Element IDs in the Automation Tree survive re-renders, so an Element an agent saw is still addressable in the next frame.
- **Same path as the user.** An agent's action runs the same Interceptors and Behaviors as the equivalent user input. There is no faster path that skips validation.
- **Audit trail.** Every agent action is recorded (which agent, which Command, which arguments) and can be shown to the user.

## Consequences

- Every built-in Component must expose complete semantics; a Component without them is incomplete, not just inaccessible.
- Automation access needs a permission boundary: an app decides which agents may read or act on which subtrees, because the Automation Tree can expose private content such as messages.
- The platform accessibility bridges are thin adapters over the same tree, so screen readers and agents always see the same UI.
- How Commands are described to agents and how external agents connect is decided in ADR-0010.
