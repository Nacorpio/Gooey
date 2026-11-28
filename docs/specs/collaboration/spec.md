# Collaboration: comments, Comment Anchors, Live Cursors, awareness and the Yjs adapter

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 21 of the Component categories in the components spec's Further Notes. It supplies what three earlier specs deferred here: the CRDT adapter for the rich-text-editing spec's `IDocumentSync`, multi-user editing for the viewers-and-canvas spec, and the general Comment Thread that the review-and-inspection spec's Review Comment Thread is a preset of. It builds on the rich-text-editing spec (Rich Text Box, Steps), the code-and-text-views spec (Text Buffer, decorations), the review-and-inspection spec (Element Anchor, Annotation Pin Layer), the identity-and-reactions spec (Persona, Avatar Group, Reaction Chips), the color spec (`Contrast`), the app-shell-and-navigation spec (Details Pane), the alerts-and-feedback spec (Notification Center) and the settings-and-preferences spec (`ISettingsStore`).

## Problem Statement

Documents, designs, code reviews, canvases and dashboards are increasingly made by several people, and by Agents, at once. Users expect to comment on a sentence, a shape or a pixel, to see who else is here and where they are working, and to watch an Agent's edits as they happen. Gooey has editors with sync seams but no way to merge concurrent edits, no comments outside the Element Reviewer, no shared notion of what a comment is attached to, and no way to show other people's cursors. Each app would build its own comments, its own anchors that break when text is edited, and its own presence, and would mix document data with throwaway cursor traffic.

## Solution

- A new **`Gooey.Collaboration`** package (depends on `Gooey.RichText`):
  - **Comment Anchor**: what a comment is attached to: a Text Range, an Element Anchor, a Canvas Point or an Image Region, kept valid through edits.
  - **Comment Thread**: comments with rich text bodies, reactions and a resolved state, stored through a public `ICommentStore` Strategy.
  - **Comment Margin**: threads laid out beside the content, aligned to their anchors.
  - **Awareness** (`IAwarenessChannel`, Stage 2): ephemeral, lossy state such as cursors, selections and viewports, separate from document sync.
  - **Live Cursors**, **Remote Selections** and the **Collaborator Bar** with **Follow Mode** (Stage 2).
- A new **`Gooey.Collaboration.Yjs`** package (Stage 3): a CRDT adapter wrapping yffi, wire-compatible with Yjs, with a public `ICollaborationTransport` and `ICollaborationPersistence`.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Comments | rich-text-editing Stage 2, code-and-text-views Stage 1, identity-and-reactions Stage 1, review-and-inspection Stage 2 (Annotation Pin Layer) | Comment Anchors, `ICommentStore`, Comment Thread, anchor decorations, Comment Margin, mentions, unread state, thread navigation |
| 2. Presence | Stage 1, viewers-and-canvas Stage 3 (Infinite Canvas) | `IAwarenessChannel`, Live Cursors, Remote Selections, Collaborator Bar, Follow Mode, "Share my cursor" |
| 3. CRDT | Stage 2, rich-text-editing Stage 4 (`IDocumentSync`) | `Gooey.Collaboration.Yjs`, `ICollaborationTransport` with a WebSocket default, `ICollaborationPersistence`, the `IDocumentSync` adapter |

The Review Comment Thread of the review-and-inspection spec becomes a preset of the Comment Thread, in that spec's own Stage 2 tickets.

Tickets are written for Stage 1 only.

## User Stories

### Comments

1. As a user, I want to comment on a sentence, a shape, an Element or a region of an image, so that my comment points at exactly what I mean.
2. As a user, I want my comment to stay on the right words when others edit around it, and to remain listed if its text is deleted, so that no comment is lost.
3. As a user, I want to write comments with formatting, mentions and emoji, react to them, edit them and resolve threads, so that discussions work as in other tools.
4. As a user, I want my comment to appear immediately and to retry if sending fails, so that I never lose what I wrote.
5. As a user, I want threads beside the content, aligned to what they discuss, and the thread I am reading to stay still, so that I follow discussions in context.
6. As a user on a narrow window, I want comments as markers that open on demand, so that comments never crowd the content.
7. As a user, I want to be notified when I am mentioned, and to see unread threads, so that I respond to what concerns me.
8. As a keyboard user, I want to jump to the next and previous thread, so that I review comments without a pointer.
9. As an app developer, I want commented content highlighted without changing the document, so that highlights never sync, undo or export.

### Presence (Stage 2)

10. As a user, I want to see who else is here and where they are working, so that we avoid editing the same thing.
11. As a user, I want others' cursors and selections in their own color with their name, moving smoothly, so that I follow their work.
12. As a user, I want to follow someone's view, and to jump to a collaborator who is off screen, so that we present and pair easily.
13. As a user, I want to stop sharing my cursor, so that I control what others see of me.
14. As a user, I want Agents' cursors and edits shown like people's, marked as Agents, so that I see what an Agent is doing as it does it.

### Sync (Stage 3)

15. As an app developer, I want to connect to existing Yjs servers, so that my Gooey app collaborates with my web app.
16. As a user, I want my edits kept while offline and merged when I reconnect, even after a restart, so that I never lose work.

### Accessibility, contributors and performance

17. As a screen reader user, I want new comments and mentions announced, and a list of who is here and where, so that I take part in collaboration.
18. As a contributor, I want anchors tested through random edits, and sync tested between two in-memory documents, so that convergence is verified exactly.
19. As a user, I want a document with 1,000 comment threads, 50 live cursors, or a flood of remote updates to stay smooth, so that collaboration never slows me down.

## Implementation Decisions

### Packages

- `Gooey.Collaboration` depends on `Gooey.RichText` and holds Comment Anchors, `ICommentStore`, the Comment Thread, the anchor decorations, the Comment Margin, and from Stage 2 `IAwarenessChannel`, Live Cursors, Remote Selections and the Collaborator Bar.
- `Gooey.Collaboration.Yjs` (Stage 3) holds the CRDT adapter, so apps that only want comments ship no native CRDT library.

### Comment Anchors

- A Comment Anchor says what a thread is attached to. Built-in kinds:
  - **Text Range**: a range in a rich text document or a Text Buffer, mapped through rich text Steps and Text Buffer edits.
  - **Element Anchor**: the Element path, Part and offset of the review-and-inspection spec.
  - **Canvas Point**: a point in Infinite Canvas world coordinates.
  - **Image Region**: a rectangle in image coordinates.
- Apps can register their own kinds.
- An anchor whose target is deleted becomes **detached**: its thread stays listed and shows the text or place it was attached to.

### Comment Thread

- A thread is a list of comments, a resolved state and an anchor.
- A comment has an author (a Persona), a time, a rich text body written in the Rich Text Box's Chat Composer mode (mentions and emoji), reactions (Reaction Chips) and an edited marker.
- `ICommentStore` is a public Strategy that loads, saves and retries; threads arrive as Signals.
- Posting is optimistic: a comment appears at once as "sending"; a failure shows retry and delete actions, and the text is never lost.
- Unread state is per user, through `ICommentStore`.

### Anchor decorations

- Commented content is marked by a decoration layer outside the document, not by a Mark, so highlights never sync, enter undo or export.
- Each anchor kind supplies its decoration: a Token background on Text Ranges in the Rich Text Box and the Code Editor, a pin through the Annotation Pin Layer on Elements and the canvas, and an outline on Image Regions.
- The active thread's decoration is stronger; resolved threads show none.

### Comment Margin

- Each thread wants to sit at its anchor's y position; overlapping threads stack, the active thread keeps its position, and its neighbors move up and down away from it, animated, snapping under Reduced Motion.
- In narrow windows, the margin collapses into anchor markers; activating one opens its thread in a Popover or in the App Shell's Details Pane.
- Only visible threads are laid out.

### Mentions, notification and navigation

- A mention in a comment raises an event that the app routes, such as into the Notification Center (`docs/specs/alerts-and-feedback/spec.md`).
- The Comment Margin and the Collaborator Bar show unread counts.
- Commands move to the next and previous thread and open it; new comments and mentions are announced politely through a throttled live region.

### Awareness and presence (Stage 2)

- `IAwarenessChannel` is a public Strategy for ephemeral, lossy state: cursor, selection, viewport and typing. It never carries document content, only positions. The app decides which fields are shared.
- **Live Cursors**: a name label and a color assigned deterministically from palette Tokens and checked with `Contrast` against the background; labels fade after a few idle seconds; positions are in document or world coordinates, sent at most 20 times a second and drawn interpolated; off-screen collaborators show as edge indicators.
- **Remote Selections**: other people's selections in their color.
- **Collaborator Bar**: an Avatar Group of who is here, with unread counts and Follow Mode, in which the local view follows a collaborator's viewport.
- A "Share my cursor" setting, stored through `ISettingsStore`, defaults to on.
- Agents always share their awareness and show an Agent badge; they comment through `comment.add`, and their comments are labeled.

### CRDT and transport (Stage 3)

- `Gooey.Collaboration.Yjs` wraps yffi, the C interface of the Rust port of Yjs (MIT licensed), through P/Invoke for NativeAOT. It is wire-compatible with Yjs, so it works with y-websocket, Hocuspocus and similar servers.
- `ICollaborationTransport` is a public Strategy; the default uses WebSockets.
- `ICollaborationPersistence` is a public Strategy that stores local updates, so offline edits survive a restart and merge on reconnect.
- The adapter implements the rich-text-editing spec's `IDocumentSync`; adapters for the Infinite Canvas and the Code Editor come later.

### Automation and Agents

- Threads appear as a list with author, time, resolved state and the anchored text.
- Live Cursors are not announced; the Collaborator Bar lists who is here and where.
- Commands: `comment.add`, `comment.reply`, `comment.edit`, `comment.resolve`, `comment.next` and `comment.previous`.

### Glossary

- `CONTEXT.md` gains a Collaboration section with Comment Thread, Comment Anchor, Comment Margin, Awareness, Live Cursor, Remote Selection, Collaborator Bar and Follow Mode.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: anchor positions, thread state, drawn pixels, Automation values, announcements, merged documents and allocations.
- **Anchor tests**: Text Ranges mapped through random rich text Step sequences and Text Buffer edits; deleted targets become detached; an Element Anchor survives a relayout.
- **Fakes through public Strategies**: `ICommentStore` (slow, failing and offline) and the settings store; in Stage 2, `IAwarenessChannel` with scripted remote peers; in Stage 3, an in-memory loopback `ICollaborationTransport` between two documents to test convergence.
- **Scripted Input Events** for writing, resolving, navigating and margin interactions.
- **The headless window in `Gooey.Testing`**, with golden images (WARP) of thread states (sending, failed, resolved, detached), margin stacking, collapsed markers and decorations at each Density, light, dark, high contrast and right-to-left, and Automation assertions on the thread list and announcements.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - Scrolling a document with 1,000 Comment Threads in the Comment Margin.
  - Stage 2: 50 Live Cursors updating at 20 Hz over the Infinite Canvas while the local user pans.
  - Stage 3: merging 10,000 remote Yjs updates into a rich text document while the user types.
- **No test-only hooks.**

## Out of Scope

- Version history, change tracking and suggestion mode: later, as their own spec.
- Hosting a collaboration server: apps use existing Yjs servers.
- Voice and video calls.
- Permissions and sharing dialogs: the app's.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- `Gooey.Collaboration` and `Gooey.Collaboration.Yjs` are noted in ADR-0021.
