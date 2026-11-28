# 10 Developer tools

Gooey has two developer tools: the **Inspector**, for looking into a running app, and the **Element Reviewer**, for judging a new Component before it ships. Both are planned; their specs are `docs/specs/developer-tools/` and `docs/specs/element-reviewer/`.

## The Inspector

The Inspector works like the developer tools in Chromium-based browsers such as Brave. It shows the Element tree of a running app, and a **Property Grid** in which you can change an Element's properties and see the result at once.

```mermaid
flowchart LR
    subgraph App["Running app"]
        Store["Element store"]
        Timeline["Frame Timeline"]
        Channel["Diagnostics channel<br/>(idle until connected)"]
    end
    subgraph Inspector["Inspector (separate process)"]
        Tree["Component tree<br/>select, search, hover to highlight"]
        Grid["Property Grid<br/>edit properties, Styles, Tokens live"]
        Styles["Resolved Styles per Part"]
        Input["Input routes"]
        Frames["Frame Timeline and Flight Recorder"]
    end
    Store <--> Channel
    Timeline --> Channel
    Channel <--> Tree
    Channel <--> Grid
    Channel --> Styles
    Channel --> Input
    Channel --> Frames
```

| Browser developer tools | Gooey Inspector |
| --- | --- |
| Elements panel (DOM tree) | Component tree, with the Element tree underneath |
| Styles panel, edit CSS live | Property Grid: properties, Style per Part, Style Variant, Tokens, edited live |
| Computed panel | Resolved Style row and layout bounds |
| Event listeners | Input route: Interceptors and Behaviors, and which one handled the event |
| Performance panel | Frame Timeline, per phase, with allocations |
| Accessibility panel | Automation Tree |
| Element picker | Hover or click in the app to select the Element |

The Inspector runs in its own process and talks to the app over a local diagnostics channel, so an app pays nothing while no Inspector is connected (ADR-0011). An edit in the Property Grid is sent as a change request and applied at the next frame boundary, like any other write from outside the UI thread.

## The Element Reviewer

The Element Reviewer opens when a new Component has been implemented. It shows the Component in a set of Scenarios and asks the reviewer, page by page, what they think of how it looks.

```mermaid
flowchart TD
    Start["New Component implemented"] --> Gallery["Show the Component in Scenarios<br/>states, Style Variants, Theme Variants,<br/>sizes, right-to-left, long text, high contrast"]
    Gallery --> Grid["Property Grid beside it<br/>change properties and watch it update"]
    Grid --> Wizard["Paged review wizard"]
    Wizard --> Q1["Page: overall look"]
    Q1 --> Q2["Page: states (hover, pressed, focus, disabled)"]
    Q2 --> Q3["Page: Theme Variants and contrast"]
    Q3 --> Q4["Page: sizes and long content"]
    Q4 --> Result["Saved review<br/>answers, comments and screenshots"]
```

The answers are stored next to the Component, so later changes can be compared against the review that approved it.

What the reviewer covers beyond the wizard (the full, numbered list is in `docs/specs/element-reviewer/spec.md`):

- **Coverage generated for you**: the state matrix from the Component's metadata, stress content (empty, huge, mixed scripts, right-to-left), DPI scales, high contrast, reduced motion, dense full-screen context, and loading and error states.
- **Feel, not just pixels**: a live playground for mouse, keyboard, touch and pen; a slowed or stepped Animation Clock; a measured input-latency readout; a keyboard-only page; a screen reader preview.
- **Numbers and regressions**: the Component's Scenario results against its budget, pixel-snapping and blur detection, and a visual diff against the last approved review.
- **A wizard that compares**: ratings plus comments, old versus new side by side, comments pinned to a region, pages that adapt to the Component kind, save and resume.
- **Workflow**: `dotnet gooey review <Component>`, a CI check for built-in Components, reviews as Markdown plus images, negative answers turned into issues, Property Grid settings exported as code or a UI Document, Theme hot reload, an Agent pre-review, several reviewers, and public APIs for Extensions to add pages, checks and editors.
