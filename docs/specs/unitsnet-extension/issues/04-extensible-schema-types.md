# JSON schemas for quantities

Status: needs-triage
Type: task
Blocked by: ui-documents 04 (schema hook for custom types)

The source generators of ADR-0010 (Command parameters) and ADR-0013 (Component properties in UI Documents) produce JSON schemas from C# types. A quantity should be described as `{ "value": number, "unit": one of the unit names }`, which the generators cannot infer from UnitsNet's types.

## What is needed

The hook itself belongs to the ui-documents spec (ticket 04). This ticket only declares quantities through it: their JSON schema and how their values are read from and written to JSON, without reflection.

## Done when

- A Command with a quantity parameter and a Component with a quantity property both get the same schema from one declaration through the hook.
- Invalid input from an LLM, such as an unknown unit, is rejected with a message the LLM can act on.
