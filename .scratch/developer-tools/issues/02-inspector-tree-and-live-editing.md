# Build the Inspector with a Component tree and live editing

Status: needs-triage
Type: task
Blocked by: 01

The out-of-process Inspector of ADR-0011, laid out like the developer tools of Chromium-based browsers such as Brave: a Component tree with search and an Element picker on the left, and the Property Grid of issue 01 on the right, plus panels for resolved Styles, input routes, the Automation Tree and the Frame Timeline.

## Done when

- Selecting an Element in the tree or by picking it in the app shows it in the Property Grid and highlights it in the app.
- Editing a property in the Property Grid changes the running app at the next frame.
- An app with no Inspector connected allocates nothing extra and draws no extra frames (measured).
