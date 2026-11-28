# Build the Agent Badge

Status: needs-triage
Type: task
Blocked by: core-framework M7 (automation) and core-framework M8 (Overlays)

Build the Agent Badge described in `../spec.md`: an expandable Component in the window's top-right corner, below the Title Bar, that shows an Agent's mission and its planned steps while it controls the UI.

## Done when

- Starting an Agent session with a mission and a plan shows the collapsed badge; ending it hides the badge.
- Expanding the badge lists every step with its state (done, running, waiting for confirmation, failed, to come), and the list updates as the Agent proceeds.
- Steps whose Command Risk is above safe ask for confirmation inside the badge.
- The badge is themeable through Tokens, appears in the Automation Tree, and works with keyboard only.
- Showing and updating the badge allocates nothing per frame (Scenario benchmark).
- The open questions in `../spec.md` are answered first.
