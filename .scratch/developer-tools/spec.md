# Developer tools: Inspector with a live Property Grid, and the Element Reviewer

Requested by the author on 2026-11-28. Both tools depend on the core framework (Element store, Signals, styling, the diagnostics channel of ADR-0011) and on a fundamental set of built-in Components, so they cannot start before those exist. A human-readable overview is in `docs/humans/10-developer-tools.md`.

## Inspector

The Inspector of `CONTEXT.md` and ADR-0011, extended so it works like the developer tools of Chromium-based browsers such as Brave:

- A Component tree of the running app, with the Element tree underneath, search, and an Element picker (hover or click in the app to select).
- A **Property Grid** Component that shows the selected Element's properties, its Style per Part, its Style Variant and the Tokens it uses, and lets the user edit any of them while the app runs. Edits apply at the next frame.
- Panels for resolved Styles and layout bounds, input routes, the Automation Tree, and the Frame Timeline with the Flight Recorder.

The Property Grid is a normal, public Gooey Component, so apps can use it too (for example in settings screens), and the Element Reviewer reuses it.

## Element Reviewer

After a new Component has been implemented, the Element Reviewer opens and:

- shows the Component in a set of Scenarios: every interaction state, every Style Variant, every Theme Variant (light, dark, high contrast), several sizes, long and empty content, and right-to-left;
- shows a Property Grid beside it, so the reviewer can change properties and watch the Component update;
- runs a paged wizard that asks the reviewer's opinion of the Component's visual representation, one topic per page, and stores the answers, comments and screenshots next to the Component.

## Constraints

- The app pays nothing while the Inspector is not connected (ADR-0011): no allocations, no extra frames.
- Edits from the Inspector go through the same queued path as any other write from outside the UI thread (ADR-0007, ADR-0017).
- The Inspector respects the privacy rules of ADR-0011: message text and field values are shown only for apps that opt in.
- Every panel and the Property Grid are built from public APIs, so Extensions can add their own panels and property editors.

## Element Reviewer features

Suggested and triaged on 2026-11-28. The author accepted every item below except 12, 13 and 20, which are listed under "Not taken" at the end of this section. Accepted items are part of the Element Reviewer's scope (issue 03).

### Coverage

1. Generate the state matrix (interaction state × Style Variant × Theme Variant × size) automatically from the Component's generated metadata.
2. Stress content: empty, one character, long unbroken words, 10k-character text, mixed scripts (Arabic, CJK, emoji with zero-width joiner), right-to-left.
3. Display conditions: DPI scales from 100 to 300 percent, high contrast, reduced motion, forced colors, small and huge containers (container queries switching).
4. Context: the Component inside a dense Chat List, beside other Components, and in a 4K full-screen layout, because density is Gooey's main goal.
5. Loading and error states for Components that load data.

### Interaction and feel

6. A live playground for mouse, keyboard, touch and pen, which captures every state the reviewer reaches.
7. A slowed or stepped Animation Clock to judge Transitions and Springs.
8. A measured input-to-photon latency readout beside the Component.
9. A keyboard-only page: focus order, focus ring visibility, every action reachable.
10. A screen reader preview: what the Automation Tree announces per state.

### Measured quality gates

11. The Component's Scenario numbers (p99 frame time, bytes per frame, memory per instance) against its budget and the last approved review.
14. Pixel-snapping and blur detection for glyphs and borders.
15. Visual regression against the last approved review, with changed regions highlighted.

### The wizard

16. A rating scale plus a free comment per topic, so answers compare over time.
17. Side-by-side comparison of the old and new version when a Component changes.
18. Comments pinned to a region of the screenshot.
19. Pages that adapt to the Component kind (IME and selection for text fields, virtualization for lists).
21. Save and resume, and skip pages the reviewer cannot judge.

### Workflow and output

22. A clear trigger: a `dotnet gooey review <Component>` tool, and a CI check that fails a built-in Component without an approved review for its current version.
23. Reviews stored as Markdown plus images next to the Component, readable in pull requests.
24. Negative answers turned into issue files in `.scratch/` with the screenshot and Property Grid values attached.
25. Export a Property Grid configuration as a C# snippet or a UI Document.
26. Theme hot reload inside the reviewer.
27. Agent-assisted pre-review from Automation Snapshots and screenshots, flagging likely problems before a human starts.
28. Several reviewers, with answers aggregated.
29. Review pages, checks and property editors registered through public APIs, so Extensions can add their own.

### Not taken

The author did not choose these on 2026-11-28. They are kept here so the numbering above stays stable.

- 12. WCAG contrast checks per Part and state, with failures marked on the image. (Themes are already checked for contrast on load, ADR-0014.)
- 13. Hit-target size (at least 24 by 24 pixels, WCAG 2.2) and clipped-text detection.
- 20. Reference screenshots of the equivalent Component in other design systems.

## Open questions

- Is the Element Reviewer started by a build step, a `dotnet` tool, or a test runner hook? "Opens after a new element has been implemented" needs a trigger.
- Where are reviews stored, and does a missing review fail CI for built-in Components?
- Does the Property Grid edit Signals directly, or only Element properties and Styles?
