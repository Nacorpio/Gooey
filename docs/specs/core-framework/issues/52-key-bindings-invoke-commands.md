# 52: Key Bindings invoke Commands

Status: ready-for-agent
Type: task
Blocked by: 50

**What to build:** a key press that matches a Key Binding runs its Command, so a shortcut and a menu item reach the same handler (ADR-0010).

- [ ] A window delivers key Input Events to a Key Binding set and the Command registry (tickets 06 and 08) after Interceptors and before the Behaviors of the focused Element, so an Interceptor can stop a shortcut and a Behavior that handles a key keeps priority over a global binding.
- [ ] A binding's scope matches the focused Element's path of scope names; a scoped binding wins over a global one.
- [ ] Multi-stroke chords wait for the next stroke while a longer chord could still match, show that a chord is pending to the app, and are cancelled by a time limit or an unmatched key.
- [ ] A key that is part of text input is not taken by a binding when an Element that takes text has focus, unless the binding says so.
- [ ] Invoking a Command from a Key Binding passes the arguments of the binding, and a failed or unknown Command is reported through the diagnostics, not thrown into input handling.
- [ ] A headless test presses keys and checks Commands run, scopes, chords and the Interceptor override.
- [ ] `docs/humans/04-input.md` replaces the sentence that delivery is future work.
