# Developer tools: Inspector with a live Property Grid, and the Element Reviewer

Requested by the author on 2026-11-28. Both tools depend on the core framework (Element store, Signals, styling, the diagnostics channel of ADR-0011) and on a fundamental set of built-in Components, so they cannot start before those exist. A human-readable overview is in `docs/humans/10-developer-tools.md`.

## Inspector

The Inspector of `CONTEXT.md` and ADR-0011, extended so it works like the developer tools of Chromium-based browsers such as Brave:

- A Component tree of the running app, with the Element tree underneath, search, and an Element picker (hover or click in the app to select).
- A **Property Grid** Component that shows the selected Element's properties, its Style per Part, its Style Variant and the Tokens it uses, and lets the user edit any of them while the app runs. Edits apply at the next frame.
- Panels for resolved Styles and layout bounds, input routes, the Automation Tree, and the Frame Timeline with the Flight Recorder.

The Property Grid is a normal, public Gooey Component, so apps can use it too (for example in settings screens), and the Element Reviewer reuses it.

## Element Reviewer

Moved on 2026-11-28 to its own spec, `docs/specs/element-reviewer/spec.md`, which keeps the feature numbers 1 to 30 below and the review record. It reuses the Property Grid of this spec.

## Constraints

- The app pays nothing while the Inspector is not connected (ADR-0011): no allocations, no extra frames.
- Edits from the Inspector go through the same queued path as any other write from outside the UI thread (ADR-0007, ADR-0017).
- The Inspector respects the privacy rules of ADR-0011: message text and field values are shown only for apps that opt in.
- Every panel and the Property Grid are built from public APIs, so Extensions can add their own panels and property editors.

## Element Reviewer features

Suggested and triaged on 2026-11-28. The author accepted every item below except 12, 13 and 20, which are listed under "Not taken" at the end of this section. Accepted items are now staged and decided in `docs/specs/element-reviewer/spec.md`; this list is kept for its numbering, and the element-reviewer spec wins where they differ (for example, issues go to GitHub, item 24).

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
24. Negative answers turned into issue files in `docs/specs/` with the screenshot and Property Grid values attached.
25. Export a Property Grid configuration as a C# snippet or a UI Document.
26. Theme hot reload inside the reviewer.
27. Agent-assisted pre-review from Automation Snapshots and screenshots, flagging likely problems before a human starts.
28. Several reviewers, with answers aggregated.
29. Review pages, checks and property editors registered through public APIs, so Extensions can add their own.

### 30. Link a review to a pull request and merge on approval (proposed, 2026-11-28)

The author asked whether a review can be linked to a specific pull request, which is then merged automatically when the review is approved. Proposed design, not yet decided:

1. **Link**: `dotnet gooey review <Component> --pr <number>` fetches the pull request, builds its exact head commit and reviews that build. The review record stores the repository, the pull request number and the head commit SHA.
2. **Report**: when the wizard finishes, the tool attaches the record's Markdown summary to the pull request, turns the reviewer's issues into review comments with their screenshot crops, and sets a required check, `gooey/element-review`, to pass or fail on that exact commit.
3. **Merge**: branch protection requires `gooey/element-review` together with the normal CI checks, and GitHub's own auto-merge merges the pull request when all of them pass. The Gooey tool never merges by itself.

Rules:

- **An approval belongs to one commit.** A new push leaves the new head commit without a passing check, so unreviewed code cannot merge on an old approval.
- **Every changed Component needs an approved record** for the head commit, or the check fails.
- **Only allowed reviewers can pass the check.** The check is set by a GitHub App or a token held only by allowed reviewers, and the record names the reviewer. GitHub does not let a pull request's author approve their own pull request, so on a solo project the check, not a GitHub review approval, carries the decision.
- **Budgets still gate the merge**: Scenario budgets and tests run as required checks too.

### The review record: everything the next iteration needs

Added on 2026-11-28 at the author's request: the reviewer must capture all the data needed to make the next iteration of the Component better. Each review is saved as one **review record**: a JSON file that follows a published schema, plus a readable Markdown summary and the images. An Agent or a developer can then turn it into concrete changes without asking the reviewer again.

A review record contains:

1. **Identity**: Component name and version, the commit it was built from, the Gooey version, and the previous review it follows (if any).
2. **Environment**: operating system and version, DPI scale, monitor size and refresh rate, GPU, Theme, Theme Variant, Density, locale and text direction, and reduced-motion and high-contrast settings.
3. **What was shown**: the full state matrix that was rendered (states, Style Variants, Theme Variants, sizes, Densities, stress content), each with a screenshot.
4. **Answers per wizard page**: the rating, the free-text comment, and a required "what would make this better?" answer when the rating is below the top, so a low score never arrives without a reason.
5. **Pinned comments**: region coordinates, a cropped screenshot, the Part under the region, and the comment text.
6. **The Property Grid edit log**: every property, Style or Token the reviewer changed, from which value to which value, and which edits they kept. Edits are the most precise signal of what the reviewer wants, so a set of kept edits can be saved as a **proposal** ("make it like this"), which is a ready-made change for the next iteration.
7. **Interaction recording**: the Input Events of the playground session with timestamps, the states reached, and any state the reviewer expected but could not reach.
8. **Measurements**: input-to-photon latency, frame time, allocations and memory per instance from the Component's Scenarios, next to the budget and to the previous review.
9. **Accessibility findings**: keyboard-only and screen reader page results, each as pass, fail or note.
10. **Comparisons**: for old-versus-new pages, which version the reviewer chose and why.
11. **Issues**: each problem the reviewer raised, with severity (blocker, major, minor, polish), the affected Part and state, and the evidence above that supports it; these become the issue files of item 24.
12. **Completeness**: the wizard does not finish until every page has an answer or an explicit skip with a reason, and the record lists anything skipped, so gaps are visible rather than silent.

The next review of the same Component opens with the previous record's issues and proposals, and asks for each whether it is now resolved.

### Not taken

The author did not choose these on 2026-11-28. They are kept here so the numbering above stays stable.

- 12. WCAG contrast checks per Part and state, with failures marked on the image. (Themes are already checked for contrast on load, ADR-0014.)
- 13. Hit-target size (at least 24 by 24 pixels, WCAG 2.2) and clipped-text detection.
- 20. Reference screenshots of the equivalent Component in other design systems.

## Open questions

Answered on 2026-11-28 in the element-reviewer spec:

- The Element Reviewer is started by `dotnet gooey review <Component>`, and a CI check reports built-in Components without an approved review.
- Reviews are stored next to the Component in `Reviews/<Component>/<version-hash>/`.
- The Property Grid edits Element properties, Styles per Part, Style Variants and Tokens, not Signals.
- The Inspector's building blocks (Element Tree View, Element Picker Overlay, Style Cascade View, Automation Tree View, Signal Graph, Performance HUD) and the Diagnostics Overlay layer are specified in `docs/specs/review-and-inspection/spec.md`, Stage 3.
