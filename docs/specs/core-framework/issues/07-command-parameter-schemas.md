# 07: Command parameter schemas for Agents

Status: ready-for-agent
Type: task
Blocked by: 06

**What to build:** every Command carries what an LLM needs to call it as a tool: a JSON schema for its parameters and a description taken from its XML documentation (ADR-0010). The AI provider layer and the System One routing both read this.

- [x] The source generator emits a JSON schema for each Command's parameters, covering their types, optional parameters and defaults.
- [x] The record's XML summary becomes the Command's description, and each parameter's documentation becomes its description in the schema.
- [x] A Command without XML documentation produces a diagnostic, since the summary is the tool description an Agent reads.
- [x] The registry exposes name, description, schema and Command Risk for every Command.
- [x] Generator tests check the schema for a sample Command with several parameter types.

## Comments

- `CommandDescriptor` is now `(Name, Risk, Description = "", ParameterSchema = CommandDescriptor.NoParameters)`. The two new values are optional so code that builds a descriptor by hand keeps compiling; generated descriptors always fill them. `CommandRegistry.Descriptors` and `TryGetDescriptor` expose all four.
- `ParameterSchema` is compact JSON text (a JSON Schema object with `properties`, `required` and `additionalProperties: false`), written at build time by `src/Gooey.Generators/CommandSchema.cs`. Mapping: `bool` boolean, integer types integer (unsigned ones get `minimum: 0`), floating types number, `string` string, `char` a one-character string, enums a string with `enum` of member names (defaults written as names), `Guid`/`DateTime`/`DateTimeOffset`/`DateOnly`/`TimeOnly`/`Uri` strings with a `format`, string-keyed dictionaries objects, other sequences arrays with `items`. Nullable types get `["<type>", "null"]`. Any other type gets no type constraint. Parameters without a default are `required`.
- The schema describes JSON, but `CommandArguments.Get<T>` still expects values of the exact .NET type. The layer that turns an Agent's JSON tool call into `CommandArguments` (enum names to enum values, JSON numbers to `int`, arrays to lists) is not built yet.
- `src/Gooey.Generators/CommandDocumentation.cs` reads the doc comment from the declaration's trivia, not `GetDocumentationCommentXml`, so it works when the app does not generate a documentation file. `<see cref>` becomes the symbol's short name, `<see langword>` the keyword, `<paramref>` the name, and whitespace is collapsed.
- New diagnostic GOOEY0004 (error): a Command without a non-empty XML summary. Every Command, also in harness source strings, needs a `/// <summary>`. A missing `<param>` is allowed; that property just has no `description`.
- `GeneratorHarness.Run` takes an optional `DocumentationMode`.
