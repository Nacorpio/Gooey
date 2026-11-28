# 05: Density picker Component

Status: ready-for-agent
Type: task
Blocked by: 04, and the first built-in Components from the `components` spec (not yet written)

**What to build:** a small picker Component that an app drops into its settings, showing every registered Density with a preview, and changing it through the `view.density` Command.

- [ ] The picker lists every registered Density by display name, including custom ones.
- [ ] Choosing one invokes `view.density`, so the picker, Key Bindings and Agents share one path.
- [ ] It has complete states (hover, pressed, focus, disabled), keyboard navigation, and full Automation Tree semantics.
- [ ] Golden images cover the picker at each Density and Theme Variant.
