# 07: Natural-language Command routing in the command palette

Status: ready-for-agent
Type: task
Blocked by: 01, 06, core-framework 06 and 07 (Command registry and schemas), and the Command Palette from commands-and-menus Stage 2 (`docs/specs/commands-and-menus/spec.md`, not yet ticketed)

**What to build:** a user types what they want in the command palette in their own words, and Gooey runs or suggests the matching Command. This is the first Gooey feature built on System One; message classification in Chat Lists, Agent safety gates, Element Reviewer visual checks and Gadget safety follow on the same foundation later.

- [ ] The palette sends the typed text as the state and a choice question whose options are the registered Commands, with their XML descriptions as criteria.
- [ ] Registries with more than 255 Commands are narrowed to at most 255 candidates before the question is sent.
- [ ] Through the confidence policy of ticket 06, a high-confidence answer runs the Command, a medium one is shown as a suggestion, and a low one leaves the palette's normal search unchanged.
- [ ] Command Risk still asks before a destructive Command runs, whatever the confidence.
- [ ] Sending typed text to System One is opt-in per app and visible to the user, and the text never appears in telemetry or logs (ADR-0011).
- [ ] With no network or no key, the palette works as plain search.
- [ ] Tests use recorded or fake answers for each confidence band, a destructive Command, a large registry, and the offline case.
