# Element Reviewer: judging a Component before it ships

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted, and issue creation was changed to GitHub issues at the author's request. This spec takes over the Element Reviewer sections of `docs/specs/developer-tools/spec.md` (the tool's description, features 1 to 30, the review record and the open questions) and replaces developer-tools ticket 03. Feature numbers stay the same, so links from other specs still hold. The Inspector and the Property Grid stay in the developer-tools spec.

## Problem Statement

Gooey promises Components that look clean and polished and feel responsive, and compares itself with Avalonia, WPF, MAUI and Electron on every measurable aspect. Golden images catch a Component that changed, but not one that was never good: a cramped focus ring, a hover color too close to the rest color, text that clips in German, a Switch that feels sluggish. Today the only gate is "a manual look", which leaves no record, covers whatever the reviewer happened to try, and cannot tell the next iteration what to fix. Nothing says when a Component must be reviewed again, and nothing stops a built-in Component from shipping without a review.

## Solution

Two packages: `Gooey.Reviewer`, a library that renders a Component's state matrix, runs the review wizard and reads and writes Review Records, and `Gooey.Tool`, the `dotnet gooey` tool whose `review` command starts it. A source generator emits each Component's review metadata, so the matrix of states, Style Variants and Theme Variants is complete without hand-written lists, and screenshots are rendered headless on WARP, so they match the golden images pixel for pixel. Each review is saved as a Review Record next to the Component, keyed by a hash of its golden images and public API, so a review stays valid through refactors and goes stale when anything a user or caller can see changes. A CI check warns, and later fails, when a built-in Component has no approved review for its current version. Later stages add the wizard, the Property Grid with Proposals, interaction and accessibility pages, measurements, GitHub issues for problems the reviewer raises, Agent pre-review, and approval tied to a pull request.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Record | components Wave 1, `Gooey.Testing` headless window | `dotnet gooey review`, review metadata, matrix screenshots, the Review Record and its schema, the version hash, storage, quick approval, the CI check as a warning |
| 2. Wizard | Stage 1, components Wave 2 (Text Box, Slider), forms-and-flows Stage 2 (Wizard) | The reviewer window with the gallery, Review Pages, ratings, pinned comments, save and resume, old-versus-new comparison, issues through `IReviewIssueSink` (GitHub by default) |
| 3. Edit | Stage 2, developer-tools 01 (Property Grid), components Wave 3 | The Property Grid beside the Component, the edit log, Proposals and their export, Theme hot reload |
| 4. Feel | Stage 2, core M6 (Animation) and M7 (Automation) | The live playground, the stepped Animation Clock, the keyboard-only page, the screen reader preview |
| 5. Measure | Stage 1, the Component's Scenarios (ADR-0012) | Budgets against the previous review, input-to-photon latency, visual regression, pixel-snapping and blur detection |
| 6. Collaborate | Stage 2, ai-providers, system-one | Agent pre-review, several reviewers with aggregated answers, linking a review to a pull request (feature 30) |

Tickets are written for the next stage only, as in the core and components specs.

## User Stories

### Starting a review

1. As a Component author, I want to run `dotnet gooey review <Component>`, so that I can review a Component whenever I choose.
2. As a maintainer, I want CI to warn, and later fail, when a built-in Component has no approved review for its current version, so that no built-in Component ships unreviewed.
3. As a Component author, I want a review to stay valid through refactors that change neither the Component's look nor its public API, so that I am not asked to re-review after a rename.
4. As a Component author, I want a review to go stale when the golden images or the public API change, so that every visible change is looked at.

### What is shown

5. As a reviewer, I want every combination of interaction state, Style Variant and Theme Variant rendered for me, so that I never miss a state the author forgot.
6. As a reviewer, I want size, DPI scale, Density, stress content and right-to-left varied one at a time, so that I see each effect without thousands of screenshots.
7. As a reviewer, I want to open any other combination on demand, so that I can check a suspicion.
8. As a Component author, I want stress content generated from built-in samples per property type, and to add my own samples with an attribute, so that long, empty and mixed-script content is always covered.
9. As a reviewer, I want the Component shown inside a dense Chat List, beside other Components and full-screen at 4K, so that I judge it where it will be used.
10. As a reviewer, I want screenshots that match the golden images exactly, so that what I approve is what CI checks.

### Judging

11. As a reviewer, I want a paged wizard with one topic per page, so that I judge one thing at a time.
12. As a reviewer, I want each page to take a rating from 1 to 5 and a comment, and to ask what would make it better when I rate below 5, so that a low score always comes with a reason.
13. As a reviewer, I want pages that fit the Component's kind, such as IME and selection for a text field, so that I am asked what matters for it.
14. As a reviewer, I want to pin a comment to a region of a screenshot, so that the author sees exactly what I mean.
15. As a reviewer, I want to save, resume and skip pages with a reason, so that a long review fits my day and gaps stay visible.
16. As a reviewer, I want the old and new versions side by side when a Component changed, so that I judge the change.
17. As a reviewer, I want the next review to open with the previous review's issues and Proposals and ask whether each is resolved, so that nothing is forgotten.
18. As a Component author, I want a quick approval from the terminal after looking at the contact sheet, so that Components can be approved before the wizard exists.

### Changing and proposing

19. As a reviewer, I want a Property Grid beside the Component, so that I can change properties, Styles, Style Variants and Tokens and watch it update.
20. As a reviewer, I want the edits I keep saved as a Proposal, so that I can say "make it like this" precisely.
21. As a Component author or an Agent, I want a Proposal exported as a C# snippet or a UI Document, so that I can apply it directly.
22. As a reviewer, I want Theme hot reload inside the reviewer, so that I can try Token changes without restarting.

### Interaction and accessibility

23. As a reviewer, I want a live playground for mouse, keyboard, touch and pen that records the states I reach, so that I judge how the Component feels.
24. As a reviewer, I want to slow down or step the Animation Clock, so that I can judge Transitions and Springs.
25. As a reviewer, I want a keyboard-only page and a screen reader preview, so that I check focus order, focus ring, reachable actions and what is announced.

### Measuring

26. As a reviewer, I want the Component's Scenario numbers next to its budget and the previous review, so that I see whether it got slower.
27. As a reviewer, I want input-to-photon latency measured beside the Component, so that "feels responsive" has a number.
28. As a reviewer, I want visual regression against the last approved review with changed regions highlighted, so that I see what changed.
29. As a reviewer, I want blurry glyphs and borders that are not snapped to pixels flagged, so that crispness is checked.

### Issues and collaboration

30. As a Component author, I want each problem a reviewer raises filed as a GitHub issue with its severity, screenshot crop and edit log, so that problems land where my team already works.
31. As an app developer without GitHub, I want problems written as Markdown issue files instead, or sent to my own tracker through a Strategy, so that I am not tied to one service.
32. As a Component author, I want an issue closed when the next review marks it resolved, so that the tracker stays true.
33. As a reviewer, I want an Agent to pre-review a Component from Automation Snapshots and screenshots, so that likely problems are flagged before I start.
34. As a maintainer, I want several reviewers' answers aggregated, so that one opinion does not decide alone.
35. As a maintainer, I want a review linked to a pull request's exact head commit, with a required check that only allowed reviewers can pass, so that unreviewed code cannot merge on an old approval.

### Reviews in pull requests

38. As a pull request reviewer, I want a screenshot of the reviewed element in the pull request that carries the review, so that I see what was approved without opening the Review Record or pulling Git LFS files.

### Extending and testing

36. As an Extension author, I want to register Review Pages, checks and property editors through public APIs, so that my Components are reviewed on what matters for them.
37. As a contributor, I want the reviewer tested through the headless window, an in-memory store and fake GitHub, so that tests need no network and no real repository.

## Implementation Decisions

### Packages

- `Gooey.Reviewer` holds the matrix renderer, the Review Record and its schema, the wizard, the Review Page registry and the Strategies below. It depends on `Gooey`, `Gooey.Components` and `Gooey.Testing`, and on the Property Grid from Stage 3.
- `Gooey.Tool` is a .NET tool, `dotnet gooey`, with a `review` command; later tools can add commands. ADR-0021 gets a note for both.

### Trigger and CI

- `dotnet gooey review <Component>` starts a review. Nothing opens automatically during a build.
- A CI check reports every built-in Component with no approved review for its current version. It starts as a warning and becomes an error once every built-in Component has an approved review (components spec, story 67).

### Version hash

- A Component's review version is a hash of its golden images and its public API surface. A refactor that changes neither keeps the approval; a visual or API change makes the review stale.

### Storage

- Reviews are stored next to the Component in `Reviews/<Component>/<version-hash>/`: `record.json`, which follows a published JSON Schema, `summary.md`, which is readable in pull requests, and PNG images, stored through Git LFS.
- Storage goes through a public `IReviewStore` Strategy; the file store is the default.
- **The pull request screenshot** (story 38): next to `record.json`, every review writes `pull-request.md`, a short Markdown block with the screenshot of the reviewed element in its default state and Theme Variant, its version hash, the rating and the approval. The screenshot is a regular PNG file kept outside Git LFS (`Reviews/<Component>/<version-hash>/pull-request.png`, small, one per review), because pull request pages show LFS pointers and not images. The pull request that adds the review shows it through the `pull-request.md` link in `summary.md`; the author pastes the block into the description, or in Stage 6 the tool posts it.

### The state matrix

- `Gooey.Generators` emits review metadata per Component: its interaction states from its Behavior, its Style Variants and its Parts (feature 1).
- Every combination of interaction state × Style Variant × Theme Variant is rendered. Size, DPI scale (100 to 300 percent), Density, stress content and right-to-left vary one at a time against the defaults. The reviewer can open any other combination on demand.
- Stress content comes from a built-in sample set per property type (feature 2): every `string` property gets empty, one character, long unbroken words, 10,000 characters, mixed scripts and emoji with zero-width joiners. Authors add samples with an attribute.
- Matrix screenshots are rendered in the `Gooey.Testing` headless window on WARP, the same pixels as the golden images. Only the playground and the latency readout use a live window on the real GPU.

### The wizard

- The wizard is built on the Wizard of the Forms and flows spec (`docs/specs/forms-and-flows/spec.md`): Review Pages are Wizard Steps, pages for the Component's kind use step visibility conditions, skipping uses skippable steps, and save and resume plugs the Review Record store into the Wizard State Store.
- Review Pages come from a fixed core set, pages for the Component's kind (feature 19), and pages registered by Extensions (feature 29). The core set: overall look, spacing and alignment, typography, color per Theme Variant, states, motion, Density, stress content, right-to-left, keyboard, screen reader, performance, and old versus new when a previous review exists.
- Each page takes a rating from 1 to 5 and a comment; a rating below 5 requires an answer to "what would make this better?".
- **Approval**: every page is answered or skipped with a reason, and no blocker or major issue is open. The record names the reviewer from their git identity; restricting who may approve comes with feature 30 in Stage 6.
- **Quick approval** (Stage 1): `dotnet gooey review <Component> --approve` records an approval with a comment after the reviewer looks at the `summary.md` contact sheet. The record marks it as quick; the CI check accepts it, and the first full wizard review replaces it.

### The Property Grid and Proposals

- The Property Grid edits Element properties, Styles per Part, Style Variants and Tokens, not Signals.
- Every edit is logged with its old and new value. The edits the reviewer keeps can be saved as a **Proposal**, a list of changes in the record, exportable as a C# snippet or a UI Document (feature 25), so an Agent can apply it.

### Issues

- Problems raised in the wizard go through a public `IReviewIssueSink` Strategy.
- **The default sink files GitHub issues**, labelled `element-review`, with the severity (blocker, major, minor, polish) and `needs-triage`. The body holds the Component, Part, state, rating and comment, a summary of the edit log and a link to the Review Record. The token comes from `gh` authentication or `GITHUB_TOKEN`.
- The GitHub API cannot attach images to issues, so screenshot crops are linked from the commit that holds the record: the tool pushes the record first, then files the issues. On a private repository, the images open only for people with access.
- A Markdown-file sink is built in for repositories without GitHub or for working offline.
- The next review asks about each open issue; an issue marked resolved is closed with a link to the new record.
- The issue sink and the pull request link (`IPullRequestHost`) share one GitHub client.

### The Review Record

The record keeps everything the next iteration needs, so a developer or an Agent can act on it without asking the reviewer again:

1. **Identity**: Component name, version hash, commit, Gooey version, and the previous record it follows.
2. **Environment**: operating system and version, DPI scale, monitor size and refresh rate, GPU, Theme, Theme Variant, Density, locale and text direction, reduced motion and high contrast.
3. **What was shown**: the rendered matrix, each cell with its screenshot, and the cell chosen as the pull request screenshot.
4. **Answers per Review Page**: rating, comment, and the "what would make this better?" answer below the top rating.
5. **Pinned comments**: region coordinates, a cropped screenshot, the Part under the region, and the text.
6. **The Property Grid edit log and Proposals**.
7. **Interaction recording**: Input Events with timestamps, states reached, and states expected but not reached.
8. **Measurements**: input-to-photon latency, frame time, allocations and memory per instance, next to the budget and the previous review.
9. **Accessibility findings**: keyboard-only and screen reader results as pass, fail or note.
10. **Comparisons**: for old-versus-new pages, which version was chosen and why.
11. **Issues**: severity, Part, state, supporting evidence, and the link to the filed issue.
12. **Completeness**: every page answered or skipped with a reason; skipped pages are listed.
13. **Approval**: full or quick, the reviewer, and the time.

### Linking a review to a pull request (feature 30, Stage 6)

1. **Link**: `dotnet gooey review <Component> --pr <number>` builds the pull request's exact head commit and reviews that build. The record stores the repository, the pull request number and the head commit.
2. **Report**: the tool posts the `pull-request.md` block, with the screenshot of the reviewed element, as a comment on the pull request and updates it when the review is replaced, attaches the summary to the pull request, turns issues into review comments with their crops, and sets the required check `gooey/element-review` on that exact commit.
3. **Merge**: branch protection requires `gooey/element-review` with the normal CI checks, and GitHub's own auto-merge merges. The tool never merges.

Rules: an approval belongs to one commit; every changed Component needs an approved record for the head commit; only allowed reviewers can set the check, through a GitHub App or a token they alone hold; Scenario budgets and tests remain required checks.

### Features carried over from the developer-tools spec

All accepted features keep their numbers; 12, 13 and 20 were not taken (contrast checks per Part, hit-target and clipped-text detection, screenshots of other design systems).

| Feature | Stage |
| --- | --- |
| 1 state matrix, 2 stress content, 3 display conditions, 22 trigger and CI check, 23 storage | 1 |
| 4 context, 5 loading and error states, 16 ratings, 17 old versus new, 18 pinned comments, 19 kind pages, 21 save and resume, 24 issues | 2 |
| 25 Proposal export, 26 Theme hot reload | 3 |
| 6 playground, 7 stepped Animation Clock, 9 keyboard-only, 10 screen reader preview | 4 |
| 8 latency, 11 Scenario numbers, 14 pixel-snapping and blur, 15 visual regression | 5 |
| 27 Agent pre-review, 28 several reviewers, 30 pull request link | 6 |
| 29 extension points | every stage, for what that stage adds |

### Glossary

- `CONTEXT.md` gains **Review Record**, **Proposal** and **Review Page**. Element Reviewer already exists.
- `docs/agents/issue-tracker.md` notes that Element Reviewer issues for this repository live on GitHub with the `element-review` label.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a reviewer, author or CI can observe**: the files written, the record's contents, the screenshots, the CI check's result and the issues filed. It never reaches into the renderer or the wizard's internals.
- **The headless window in `Gooey.Testing` on WARP renders the matrix**, as for golden images.
- **Generator tests** compare emitted review metadata with snapshot files.
- **The CLI runs in-process** through its public entry point against a temporary folder.
- **An in-memory `IReviewStore`** replaces the file system where files are not the point.
- **Version hash tests** change a golden image or the public API and check that the review goes stale, and change only a method body and check that it stays approved.
- **A fake `IReviewIssueSink` and a fake GitHub client** record issues and checks, so no test needs a network or a token (Stages 2 and 6).
- **The Agent pre-review** runs against recorded responses from the ai-providers recording and replay middleware (ai-providers 10).
- There are no test-only hooks; fakes are passed only through public Strategies.
- **Prior art**: the components spec's golden-image grid and done-checklist, and the core spec's headless window.

## Out of Scope

- The Inspector and the Property Grid themselves: the developer-tools spec.
- WCAG contrast checks per Part, hit-target size and clipped-text detection, and reference screenshots from other design systems (features 12, 13 and 20, not taken).
- Merging pull requests from the tool: GitHub's auto-merge does that.
- Trackers other than GitHub and Markdown files ship as apps' own `IReviewIssueSink` implementations, not in Gooey.

## Further Notes

- Stage 1 is ticketed first; later stages are ticketed when they become next.
- Wave 1 Components are reviewed with quick approvals once Stage 1 lands, and again with the wizard once Stage 2 lands.
- `docs/humans/10-developer-tools.md` describes the Element Reviewer and is updated in the same change as the first Stage 1 code.
- The reviewer's Components (State Matrix Grid, Image Diff View, Annotation Pin Layer, Review Page Frame, Approval Bar and others) are specified in `docs/specs/review-and-inspection/spec.md`. Features 12 and 13 return there as the informational Contrast and Hit Target overlays, with no gate.
