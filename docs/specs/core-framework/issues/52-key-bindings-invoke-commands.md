# 52: Key Bindings invoke Commands

Status: resolved
Type: task
Blocked by: 50

**What to build:** a key press that matches a Key Binding runs its Command, so a shortcut and a menu item reach the same handler (ADR-0010).

- [x] A window delivers key Input Events to a Key Binding set and the Command registry (tickets 06 and 08) after Interceptors and before the Behaviors of the focused Element, so an Interceptor can stop a shortcut and a Behavior that handles a key keeps priority over a global binding.
- [x] A binding's scope matches the focused Element's path of scope names; a scoped binding wins over a global one.
- [x] Multi-stroke chords wait for the next stroke while a longer chord could still match, show that a chord is pending to the app, and are cancelled by a time limit or an unmatched key.
- [x] A key that is part of text input is not taken by a binding when an Element that takes text has focus, unless the binding says so.
- [x] Invoking a Command from a Key Binding passes the arguments of the binding, and a failed or unknown Command is reported through the diagnostics, not thrown into input handling.
- [x] A headless test presses keys and checks Commands run, scopes, chords and the Interceptor override.
- [x] `docs/humans/04-input.md` replaces the sentence that delivery is future work.

## Comments

- `Window.KeyBindings` (a `KeyBindingSet`) is looked up in `Window.Dispatch`, with two hooks in `Window.Input.cs` that call `KeyBindingRouter` (`src/Gooey/Input`): `Begin` after the Interceptors, `End` after the Behaviors. The rest is in `Window.KeyBindings.cs`.
- The ticket asks for bindings "before the Behaviors" and for a Behavior to keep priority over a global binding. Both hold: a binding in a scope on the focused path runs before the Behaviors, and a global binding runs after them when none handled the key. A Behavior therefore also sees the first stroke of a global chord.
- Scopes come from a `KeyScopeBehavior` on an Element; an Element that takes text has a `TextInputBehavior`. Typing keys (no Ctrl, Alt or Meta; not F-keys, Escape, Insert, PrintScreen, Pause, ContextMenu) are not taken there unless the binding sets `allowInTextInput` (new `KeyBinding.AllowInTextInput`, JSON `allowInTextInput`). The rule applies to the first stroke of a chord.
- Chords: `PendingChord`, `PendingChordChanged`, `KeyChordTimeout` (one second). The time limit is a Wake-up on the Animation Clock and is also checked at the next key, so a paused clock is deterministic in tests. A key that does not continue a chord cancels it and is swallowed, as editors do. The character report after a key that a binding took is dropped.
- Failures: `Window.CommandFailed` raises a `CommandFailure` (`UnknownCommand` or `Failed`, with the exception). A binding set built against another registry than the window's is how an unknown Command shows up at run time.
- `KeyBindingSet` gained span-based `TryResolve` and `IsPrefix` (public) and scope-only lookups (internal) over alternate lookups, so resolving allocates nothing.
- Not done: layering of user bindings over defaults, and menu items that show their shortcut.
