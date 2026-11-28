# Commands and menus: Menus, Context Menus, the Command Palette, Toolbars and the Shortcut Overlay

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is the fourth Component category spec listed in the components spec's Further Notes. Components Wave 3 keeps Menu, Context Menu, Menu Bar and Command Palette for timing; this spec specifies their behavior in depth and adds the Toolbar, the Command Bar and the Shortcut Overlay. It builds on the core framework spec (Commands, Command Risk, parameter schemas, Key Bindings, Overlays, Automation), ADR-0010 and ADR-0022, and the forms-and-flows spec (Validators for Command arguments).

## Problem Statement

Commands are how Gooey apps, users and Agents act (ADR-0010), but users mostly reach them through menus, the palette and toolbars, and those are where frameworks feel least native. Custom-drawn menus close when the pointer moves diagonally to a submenu, open on mouse down instead of up, ignore Shift+F10 and the Menu key, show "Ctrl++" for a key that is printed differently on the user's keyboard, and forget access keys. Context menus are hard to extend from a parent or an Extension, palettes cannot ask for a Command's arguments, toolbars overflow badly, and nothing teaches users the shortcuts they could use. The components spec names these Components in Wave 3 with one user story for all menus; the Chat List (Stage 3) and System One (ticket 07) wait on them.

## Solution

A public **Command Item** Behavior turns any Command into a menu row, a palette row or a toolbar button, with its name, icon, Key Binding text, enabled and checked state and Command Risk, from one source. On top of it, in `Gooey.Components`:

- **Menu** and **Menu Bar** with native keyboard, access keys, check and radio items, and submenus with a safe triangle.
- **Context Menu**, opened the way Windows opens them, filled by a chain of providers from the Element, its ancestors and Extensions.
- **Command Palette** with modes from a registry and step-by-step entry of Command arguments.
- **Toolbar** and **Command Bar** with overflow by priority, through the Overflow Behavior (`docs/specs/layout-and-docking/spec.md`).
- **Shortcut Overlay**, which shows the Key Bindings of what is on screen.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Menus | core M8 (Overlays), core-framework 06 and 08 (Commands, Key Bindings as data) | The Command Item Behavior, Key Binding text, Menu, Context Menu with providers, Menu Bar, Automation, the Context Menu Scenario. Unblocks chat-list Stage 3 |
| 2. Command Palette | Stage 1, forms-and-flows Stage 1 (Validators), core-framework 07 (parameter schemas) | Palette modes, Command arguments, inline Command Risk, the details below. Unblocks system-one 07 |
| 3. Toolbars and Shortcut Overlay | Stage 1 | Toolbar, Command Bar, Shortcut Overlay |

Tickets are written for Stage 1 only.

## User Stories

### Commands everywhere

1. As an app developer, I want a Command to look and behave the same in a menu, the palette and a toolbar, with its name, icon, shortcut, enabled and checked state, so that I describe it once.
2. As a user, I want shortcuts shown with the keys printed on my keyboard, including chords such as Ctrl+K Ctrl+S, so that I can press what I read.
3. As a user, I want risky Commands marked, so that I notice before I run one.
4. As an app developer, I want to use the Command Item Behavior on my own Elements, so that my custom Components show Commands the same way.

### Menus

5. As a user, I want submenus to stay open while I move the pointer diagonally toward them, so that menus do not close under me.
6. As a keyboard user, I want arrows, Right and Left for submenus, type-ahead by first letters, Enter or Space to run, and Esc to close one level, so that I use menus without a mouse.
7. As a Windows user, I want access keys underlined while I hold Alt, so that I can run menu items with letters.
8. As a user, I want check and radio items in menus, so that I can toggle options and pick one of several.
9. As a user, I want disabled items visible but skipped by the keyboard, with a tooltip saying why, so that I know the option exists and why I cannot use it.
10. As a user, I want a Menu Bar that Alt or F10 focuses, with access keys, arrows across menus and hover switching, so that classic menus work as on any Windows app.
11. As a macOS user, I want the app's menus in the system menu bar later, so that the app feels native there.

### Context Menus

12. As a user, I want a context menu to open when I release the right button, press the Menu key or Shift+F10, or long-press with touch or pen, so that it works with every input.
13. As a keyboard user, I want Shift+F10 to open the menu at the focused Element, not where the mouse happens to be, so that the menu appears where I am working.
14. As a user, I want context menus to stay on screen near edges and to work even when they are larger than the window, so that nothing is cut off.
15. As an app developer, I want an Element's context menu to include items from its ancestors, such as a message's menu including the Chat List's items, so that I add common items once.
16. As an Extension author, I want to add items to context menus, so that my Extension appears where users work.
17. As a user, I want Cut, Copy, Paste and Select All in every text context menu, so that text editing is consistent.

### Command Palette

18. As a user, I want to type `>` for Commands and other prefixes for other things, such as `@` for symbols or `#` for messages, so that one palette finds everything.
19. As an app or Extension author, I want to register my own palette modes, so that users find my app's things there.
20. As a user, I want the palette to ask for a Command's arguments one at a time, with choices and checks, so that I can run Commands that need input without a dialog.
21. As a user, I want to confirm a risky Command inside the palette, so that I am protected without leaving the keyboard.
22. As a user, I want matched characters highlighted, recent Commands first and disabled Commands hidden unless I ask, so that results are easy to scan.

### Toolbars

23. As a user, I want toolbar items that do not fit to move into a "More" menu by priority, so that the most important ones stay visible.
24. As a keyboard user, I want a toolbar to be one Tab stop with arrows moving inside it, so that toolbars do not trap me in long Tab sequences.
25. As a user, I want each toolbar item's tooltip to show its name and shortcut, so that I learn the shortcut.
26. As an app developer, I want a Command Bar with primary Commands shown and secondary Commands in its "More" menu, so that I get a standard app bar without layout work.

### Shortcut Overlay

27. As a user, I want to hold Ctrl or press `?` to see the shortcuts of what is on screen, so that I learn them where I need them.
28. As a user, I want a searchable list of every shortcut, with conflicts highlighted, so that I can find and fix them.

### Accessibility, Agents and contributors

29. As a screen reader user, I want menus, items, check and radio states and the Menu Bar announced with their native roles, so that custom menus sound native.
30. As an Agent author, I want the Commands behind menus, the palette and toolbars to be the same ones I run, so that my Agent does not click through menus.
31. As a contributor, I want a fake keyboard layout, fake providers and pointer-path tests for the safe triangle, so that the subtle parts are tested.
32. As a contributor, I want a Scenario that measures how fast a context menu opens on a message in a long Chat List, so that menus feel instant.

## Implementation Decisions

### The Command Item Behavior

- A public Behavior that presents a Command: display name and icon from the Command's metadata, Key Binding text, enabled state from the Command's can-run Signal, checked state for toggle Commands, and a Command Risk marker for risky Commands.
- Menus, the palette and toolbars all use it, so a Command reads the same everywhere. Apps can use it on their own Elements.

### Key Binding text

- Key Bindings are formatted for the platform and for the active keyboard layout: a binding stored as a virtual key shows the key printed on the user's keyboard (on Windows through `MapVirtualKeyEx` with the active layout). Chords show as sequences, such as Ctrl+K Ctrl+S.
- Layout changes update the text through a platform keyboard-layout service.

### Menu

- Submenus open after a hover delay (a Token). A safe triangle between the pointer and the open submenu keeps it open while the pointer moves toward it.
- Keyboard: arrows, Right opens a submenu, Left closes it, type-ahead by first letters, Enter or Space runs the item, Esc closes one level.
- Access keys are underlined while Alt is held.
- Check and radio items. Disabled items stay visible, are skipped by the keyboard, and can show a tooltip with the reason.
- Menus are Overlays and move to a borderless operating-system window when they do not fit (ADR-0022).

### Context Menu

- Opens on right mouse up, as `WM_CONTEXTMENU` does on Windows; on the Menu key or Shift+F10, anchored to the focused Element; and on a long press for touch and pen.
- Opens at the pointer or anchor and flips at screen edges.
- Content comes from a public provider Strategy chain: the Element's own items, then contributions from its ancestors along the input route, then Extensions. Items are grouped into sections with separators and ordered by group and priority.
- Text Elements contribute Cut, Copy, Paste and Select All.

### Menu Bar

- Alt or F10 moves focus to it. Access keys, arrows across menus, and hover switching while one menu is open.
- On macOS, the native menu bar is used through a platform service; this is a requirement for the macOS backend, not ticketed here.

### Command Palette (Stage 2)

- Keeps the components spec's decisions: `palette.open` on Ctrl+Shift+P, an `ICommandPaletteProvider` ranking Strategy, recent Commands first, Key Bindings shown, Command Risk.
- **Modes** come from a public registry. `>` (Commands) is built in; apps and Extensions register more, each with its own provider and row template. With no prefix, the app's default mode runs.
- **Arguments**: choosing a Command with a parameter schema (core-framework 07) prompts for one parameter at a time, with choices, free text or both, checked by the forms-and-flows Validators; Back returns to the previous step.
- Command Risk is confirmed inline before running.
- Results are virtualized, matched characters are highlighted, and disabled Commands are hidden by default with a toggle to show them with the reason.

### Toolbar and Command Bar (Stage 3)

- A **Toolbar** is a row of Command items: Icon Buttons, toggles, split buttons and drop-downs. Items that do not fit move into a "More" menu by priority.
- The Toolbar is one Tab stop; arrows move inside it (the WAI-ARIA toolbar pattern). Each item has a Tooltip with its name and Key Binding.
- A **Command Bar** is a Toolbar preset with primary Commands (label under, beside or hidden) and secondary Commands always in the "More" menu.

### Shortcut Overlay (Stage 3)

- Holding Ctrl for a moment (a Token), or pressing `?` outside text input, shows Key Binding badges next to visible Elements whose Commands have bindings.
- A "show all" panel lists every binding, searchable, with conflicts highlighted.
- Esc or releasing Ctrl closes it. With reduced motion, badges appear without animation.

### Automation and Agents

- Roles: `menu`, `menuitem`, `menuitemcheckbox`, `menuitemradio`, `menubar`, `toolbar`, with names, states and access keys (ADR-0008).
- Agents run the Commands directly (ADR-0010); menus, the palette and toolbars are views of the same Commands.

### Package

- Everything lives in `Gooey.Components`.

### Glossary

- `CONTEXT.md` gains a Menus section with Command Item, Context Menu, Context Menu Provider, Palette Mode, Toolbar, Command Bar and Shortcut Overlay.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: which menu opens where, which item is focused, which Command runs, the Key Binding text, the Automation Tree and allocations.
- **The headless window in `Gooey.Testing`** is the main seam. Pointer, keyboard and touch input go through the public input path, and context-menu requests come through the platform service.
- **A fake keyboard layout**, supplied through the platform's keyboard-layout service, tests Key Binding text for US, German, French and Nordic layouts.
- **Fake context menu providers**, supplied through the Strategy, test the chain order and Extension contributions.
- **Pointer-path tests** for the safe triangle: a diagonal move toward a submenu keeps it open; a move along the menu switches it.
- **Golden images** (WARP) of menus and the Menu Bar in each state, check and radio items, disabled items, access-key underlines, each Density, right-to-left, light, dark and high contrast.
- **Automation Tree assertions** for roles, states and access keys.
- **Scenario** (ADR-0012): opening a message's Context Menu in a Chat List of 100,000 messages. The menu is visible in the first frame after the input, nothing is allocated after warm-up, and frames stay at a p99 under 8 ms.
- **No test-only hooks.**

## Out of Scope

- Ribbon UI.
- Radial or pie menus.
- The native macOS menu bar implementation: the macOS backend.
- Customizing toolbars by drag and drop.
- Editing Key Bindings in a settings page: a later spec; the Shortcut Overlay only shows them.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- Components Wave 3 still lists Menu, Context Menu, Menu Bar and Command Palette for timing; this spec owns their behavior.
- Matched characters in the Command Palette draw with Highlighted Text and match through `ITextMatcher`, with Keep Match Visible (`docs/specs/text-display-helpers/spec.md`).
