# 04 Input

An **Input Event** is one user input that reaches an Element: a pointer move, a key press, a wheel tick, or one step of an IME composition. Gooey routes it through a fixed, inspectable path.

## The route of one Input Event

```mermaid
flowchart TD
    OS["Operating system message<br/>(WM_POINTER, WM_KEYDOWN, IME)"] --> Platform["Platform layer<br/>converts to an Input Event struct"]
    Platform --> Hit["Hit test<br/>finds the target Element<br/>(walks bounds arrays, topmost first)"]
    Hit --> Path["Build the route<br/>root ... parent ... target"]
    Path --> Intercept{"Interceptors<br/>root to target"}
    Intercept -- handled --> Done["Stop"]
    Intercept -- continue --> Behaviors{"Behaviors on the target<br/>then bubbling up to the root"}
    Behaviors -- "maps to a Command" --> Command["Command registry<br/>e.g. message.send"]
    Behaviors -- "changes interaction state" --> State["State change<br/>swaps a Style table index"]
    Command --> Handler["Command handler"]
    State --> Invalidate["Invalidate the Element<br/>(recorded as an Invalidation Cause)"]
```

- **Interceptors** see the event first, from the root down to the target. They exist so an app or Extension can change input handling without replacing a Component, for example to block typing in a read-only chat.
- **Behaviors** then handle the event on the target and bubble it up. A Behavior either changes interaction state (hovered, pressed, focused) or invokes a Command.
- **Key Bindings** map key combinations to Commands, so Behaviors and shortcuts reach the same handler.

## Why Commands sit at the end

A Command is a named intent, such as `message.send`, independent of the input that triggered it. The Enter key, a Send button, the command palette and an Agent all invoke the same Command, so a feature reachable from the keyboard is automatically reachable for Agents (ADR-0010).

```csharp
// Planned API.
/// <summary>Sends the draft in the composer to the current conversation.</summary>
[Command("message.send", Risk = CommandRisk.Destructive)]
public sealed partial record SendMessage(string? Text = null);

// A Key Binding, which users can change.
keyBindings.Bind("Enter", Commands.Message.Send);

// An Interceptor that blocks sending while offline.
composer.Intercept<KeyInput>(static (in KeyInput key, ref InputContext context) =>
{
    if (key.Is(Keys.Enter) && !context.Environment.Get<Connection>().IsOnline)
        context.Handle();
});
```

The Command declaration and the registry exist today. The source generator gives each Command record a registry entry (its name and Command Risk) and a factory that builds the record from named arguments, so a handler is bound without reflection and works under NativeAOT. The build fails when a Command has no Command Risk or when two Commands share a name.

```csharp
var registry = new CommandRegistry();
registry.Register<SendMessage>(command => composer.Send(command.Text));

// How a Key Binding, the command palette or an Agent reaches the same handler.
registry.Invoke("message.send", new(new Dictionary<string, object?> { ["Text"] = "Hello" }));
```

Each registry entry also carries what an Agent needs to call the Command as a tool: a description, taken from the record's XML summary, and a JSON schema of its parameters, with their types, defaults and the documentation of each `<param>`. Both are generated at build time, so reading them costs nothing at run time. The build also fails when a Command has no XML summary, because that summary is the tool description an Agent reads.

```csharp
foreach (var command in registry.Descriptors)
    tools.Add(new(command.Name, command.Description, command.ParameterSchema, command.Risk));
```

## Allocation rules

Input Events are structs, routes are built into a reused buffer, and Behaviors run only when an event arrives. Moving the mouse over a long Chat List allocates nothing (ADR-0005). Input Events use a `[Union]` struct rather than the C# 15 `union` keyword with struct cases, because the keyword boxes each value (see `docs/research/csharp-15.md`).
