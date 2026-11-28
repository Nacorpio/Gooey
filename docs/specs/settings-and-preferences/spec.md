# Settings and preferences: the settings model, the settings store and the Settings Page

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 15 of the Component categories in the components spec's Further Notes. It also defines the settings store that the density, ui-scale, data-views, identity-and-reactions, advanced-inputs and layout-and-docking specs already use without a definition. It builds on the core framework spec (Signals), the components spec, the app-shell-and-navigation spec (Navigator, Navigation View), the forms-and-flows spec (Validators), the alerts-and-feedback spec (Info Bar), the agents spec (Approval Prompt) and ADR-0010 (generated schemas).

## Problem Statement

Every app has settings, and nearly every app builds its settings screen by hand: a page per section, a control per value, a search that misses half the options, and storage code that loses values when the app is upgraded or a file is half-written during a crash. Gooey features already store per-user values (Density, UI Scale, Data Grid layouts, emoji recents, search history, Dock layouts) through a "settings store" that no spec defines, so each would invent its own file format and scope rules. Agents that operate an app through Automation can change any value, including ones that should not change without the user's consent.

## Solution

- A **settings model**: apps declare settings as typed C# records with attributes. A source generator produces a schema for each setting (key, type, default, range, category, description, keywords, restart needed, risk), and each setting reads as a Signal.
- A **settings store**: a public `ISettingsStore` Strategy with a default JSON file per user, atomic and debounced writes, scopes (default, user, workspace), machine policy locks, migration between versions, and reloading after outside edits.
- Five Components in `Gooey.Components`:
  - **Settings Page**: generated from the schema, with sections, search, deep links and instant apply with Undo.
  - **Settings Row**: the Windows 11 card style with an icon, a header, a description and the control.
  - **Key Binding Editor**: every Command with its bindings, conflicts and the Shortcut Recorder.
  - **Theme Gallery**: live previews of Themes and Densities, and "Follow system".
  - **About dialog**: version, third-party licenses and update status.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Model and store | core M2 (Signals), components Waves 1 and 2 | The schema generator, settings as Signals, `ISettingsStore` and the JSON file store, scopes, policy locks, migration, the Settings Row, Density and UI Scale on the model |
| 2. Settings Page | Stage 1, app-shell-and-navigation Stage 1, forms-and-flows Stage 1, alerts-and-feedback Stage 1, components Wave 3 (Toast), agents Stage 1 (Approval Prompt) | Generation, search, deep links, instant apply with Undo, the restart Info Bar, modified dots and reset, Agent writes gated by risk |
| 3. Editors and dialogs | Stage 2, data-views Stage 2, advanced-inputs Stage 4 (Shortcut Recorder) | Key Binding Editor, Theme Gallery, About dialog, export and import |
| 4. Raw JSON view | Stage 3, code-and-text-views Stage 1 (Code Editor) | Editing the settings file as JSON with schema completion |

Tickets are written for Stage 1 only.

## User Stories

### Declaring and storing settings

1. As an app developer, I want to declare settings as a typed record with attributes, so that I get a schema, defaults and a Settings Page without writing them by hand.
2. As an app developer, I want each setting to read as a Signal, so that changing it updates only what depends on it.
3. As a user, I want my settings to survive a crash during a save, so that I never lose them to a half-written file.
4. As a user, I want my settings kept when I upgrade the app, even when a setting was renamed or changed type, so that upgrades never reset my preferences.
5. As a user, I want to go back to an older version without losing settings the older version does not know, so that downgrades are safe.
6. As a power user, I want to edit the settings file by hand while the app runs and see the change applied, so that I can script my setup.
7. As an IT administrator, I want to lock settings through Group Policy, so that managed machines stay compliant.
8. As an app developer, I want workspace settings that override user settings, so that a project can carry its own preferences.
9. As an app developer, I want the compiler to stop me from storing a password in settings, so that secrets never land in a plain file.
10. As an app developer, I want to replace the store, so that my app can sync settings through my own service.

### Settings Page

11. As a user, I want a settings page with sections and a control for each setting, so that I find and change options easily.
12. As a user, I want to search settings by name, description and keywords, with matches highlighted, so that I find an option without knowing its section.
13. As a user, I want a change to apply at once and to undo it from a Toast, so that trying a setting is safe.
14. As a user, I want settings that need a restart marked, and a "Restart now" button, so that I know why a change has not taken effect.
15. As a user, I want to see which settings I changed and reset them one by one or by section, so that I can get back to the defaults.
16. As a user, I want a locked setting shown with a lock and the reason, so that I know why I cannot change it.
17. As an app developer, I want to link to a single setting, so that an Info Bar or an error message can send the user straight to it.
18. As an app developer, I want to replace the row for one setting with my own template, so that special settings get special controls.

### Settings Row

19. As an app developer, I want a settings row with an icon, a header, a description and the control at the end, in an expandable and a clickable variant, so that custom settings screens look native.
20. As a user on a narrow window, I want the control to move below the text, so that nothing is cut off.

### Editors and dialogs

21. As a user, I want to see every Command with its shortcuts, find conflicts and record new shortcuts, so that I can make the keyboard work my way.
22. As a user, I want to pick a Theme from live previews and choose to follow the system's light, dark and high contrast modes, so that I see the result before I choose.
23. As a user, I want an About dialog with the version, licenses and update status, so that I know what I run.
24. As a user, I want to export my settings and import them on another machine, so that I set up once.
25. As a power user, I want to edit the settings as JSON with completion, so that I can change many settings quickly.

### Agents, contributors and performance

26. As an Agent author, I want to read and change settings through Automation, so that my Agent can configure the app for a task.
27. As a user, I want an Agent's change to a risky setting to wait for my approval, so that no Agent weakens my app behind my back.
28. As a contributor, I want a fake store, a temporary folder for the file store and a fake policy source, so that storage is tested deterministically.
29. As an app developer, I want 2,000 settings to load in under 5 ms and 10,000 writes per second to cost one file write per debounce period, so that settings never slow the app.

## Implementation Decisions

### Packages

- The core package holds `ISettingsStore` and the settings model, because Density and UI Scale need them before any Component exists.
- `Gooey.Generators` holds the schema generator.
- `Gooey.Components` holds the Settings Page, Settings Row, Key Binding Editor, Theme Gallery and About dialog.

### Settings model

- Settings are declared as C# records with attributes. A source generator produces, for each setting, its key (a public contract, ADR-0023), type, default, range, category, description, search keywords, whether it needs a restart, and its risk.
- Each setting reads as a Signal (ADR-0017); writes go through the store.
- The generator reports an error for a setting marked as a secret, and for any setting whose name looks like a key, token or password. Secrets go through `ICredentialSource` (`docs/specs/ai-providers/spec.md`).

### Settings store

- `ISettingsStore` is a public Strategy. The default stores one JSON file per user at `%LOCALAPPDATA%\<app>\settings.json`.
- Writes are atomic (a temporary file, then a replace) and debounced by a Token (500 ms by default).
- Scopes from lowest to highest: default, user, and an optional workspace. The effective value is the highest scope that sets it.
- Machine policy is read from the registry for Group Policy. A locked setting cannot be changed by anyone, and its lock and reason are exposed.
- No roaming: syncing between machines is the app's, by replacing the store.
- The store watches its file and reloads it after outside edits; changed values arrive as Signal updates. A malformed file is ignored, the last good values stay, and an Info Bar names the error.

### Migration

- Each settings record has a version.
- `[SettingRenamedFrom("old.key")]` moves a stored value to a renamed key.
- A type change goes through a migration method that the generator calls in version order.
- Unknown stored keys are kept, so a downgrade loses nothing.
- A stored value that is no longer valid falls back to the default, and the fallback is logged.

### Settings Page (Stage 2)

- Generated from the schema: categories become sections in a Navigation View (`docs/specs/app-shell-and-navigation/spec.md`).
- The control follows the type: Switch for `bool`, Select or Radio Group for an enum, Number Box or Slider for numbers, Text Box for strings, Color Field for colors (`docs/specs/color/spec.md`), Shortcut Recorder for key bindings, Date Picker for dates. An app can replace any row with its own template.
- Search covers names, descriptions and keywords, and highlights matches.
- Deep links `settings/<section>/<key>` go through the Navigator.
- Changes apply at once, with Undo in a Toast. Invalid values are stopped by Validators (`docs/specs/forms-and-flows/spec.md`) and never reach the store.
- Settings that need a restart get a badge, and an Info Bar offers "Restart now".
- A dot marks settings that differ from their default; reset works per row and per section.

### Settings Row

- The Windows 11 SettingsCard and SettingsExpander style: an icon, a header, a description, and the control at the end.
- Variants: plain, expandable with nested rows, and clickable to open a sub-page.
- On the compact Size Class (`docs/specs/layout-and-docking/spec.md`) the control wraps below the text.

### Editors and dialogs (Stage 3)

- **Key Binding Editor**: a searchable Data Grid of every Command with its bindings, the source of each binding (default, user, Extension), conflict marks, the Shortcut Recorder (`docs/specs/advanced-inputs/spec.md`) and reset.
- **Theme Gallery**: live thumbnails of each Theme at the chosen Density, and "Follow system" for the operating system's light, dark and high contrast modes.
- **About dialog**: the version, third-party license notices generated at build time from the package graph, and update status from a public update Strategy. Gooey ships no updater.
- Export and import of a settings file.

### Raw JSON view (Stage 4)

- The settings file in the Code Editor, with completion and validation from the schema.

### Agents

- Settings are readable and writable through Automation (ADR-0008).
- Each setting declares a risk, as Commands do. An Agent may change safe settings; any other change waits for the user in an Approval Prompt (`docs/specs/agents/spec.md`). Changing a setting locked by policy is refused for everyone.

### Existing users of the store

- Density, UI Scale, Data Grid layouts, emoji recents, Search Box history and Dock layouts all store through `ISettingsStore`. Density and UI Scale move onto the settings model in Stage 1; the others adopt it when they are built.

### Glossary

- `CONTEXT.md` gains a Settings section with Setting, Settings Store, Settings Scope, Policy Lock, Settings Page and Settings Row.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: effective values, the stored file, Signal updates, drawn pixels, Automation values and allocations.
- **A fake `ISettingsStore`** and a **fake policy source**, supplied through public Strategies.
- **A temporary folder** for the file store checks atomic writes, debouncing, reloading after outside edits and malformed files.
- **Migration tests** load stored files from older versions, with renamed keys, changed types, unknown keys and invalid values.
- **Generator tests** check the schema and the errors for secrets.
- **The headless window in `Gooey.Testing`**, golden images (WARP) of the Settings Row in each variant, Density, right-to-left, light, dark and high contrast, and Automation assertions.
- **Scenarios** (ADR-0012):
  - Loading 2,000 settings at startup in under 5 ms.
  - 10,000 writes per second coalesced into at most one file write per 500 ms, at 0 bytes allocated per frame.
  - Stage 2: typing into the search of a Settings Page with 2,000 settings, at a p99 frame time under 8 ms and 0 bytes allocated per keystroke after warm-up.
- **No test-only hooks.**

## Out of Scope

- Syncing settings between machines: apps replace the store.
- Storing secrets: `ICredentialSource`.
- An updater: apps supply the update Strategy.
- Per-Element persisted state that is not a user preference, such as scroll positions.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 to 4 are ticketed when they become next.
- The density spec's ticket 04 and the ui-scale spec store through this spec's `ISettingsStore`; ticket 06 of this spec moves them onto the settings model.
- Undo on the Settings Page uses the Undo Stack of `docs/specs/viewers-and-canvas/spec.md`.
- The Voice Message's playback speed is stored per user through `ISettingsStore` (`docs/specs/media-and-audio/spec.md`).
