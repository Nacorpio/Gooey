# Build the Element Reviewer

Status: wontfix
Type: task
Blocked by: 01, and components Wave 3

Superseded on 2026-11-28 by `docs/specs/element-reviewer/spec.md` and its tickets, which stage this work. Kept so links to it still resolve.

After a new Component is implemented, the Element Reviewer opens it in a gallery of Scenarios (every interaction state, Style Variant and Theme Variant, several sizes, long and empty content, right-to-left), shows a Property Grid beside it, and runs a paged wizard that asks the reviewer's opinion of the Component's visual representation, one topic per page. Answers, comments and screenshots are stored next to the Component.

## Done when

- Running the reviewer for a Component shows the gallery, the Property Grid and the wizard.
- Each wizard page asks one question about the visual representation and offers a free-text comment.
- Results are saved in a reviewable file next to the Component.
- The accepted features in `../spec.md` ("Element Reviewer features", every numbered item except 12, 13 and 20) are built, or split into their own issues.
- The open questions in `../spec.md` (trigger, storage, CI rule) are answered first. Items 22 and 23 propose answers to the first two.
