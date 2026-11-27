# Make value input Behaviors generic over the value type

Status: needs-triage
Type: task

A Quantity Input is a number input with different parsing and formatting. If the core's value input Behaviors only handle numbers and text, the UnitsNet Extension would have to copy them, and so would every other Extension with its own value type (money, dates in other calendars, coordinates).

## What is needed

Value input Behaviors in the core take their value type as a type parameter, and receive a parse and format strategy for it, so an Extension supplies only the strategy.

## Done when

- The core number input is itself built from the generic Behavior with a number strategy.
- A test Extension type (not UnitsNet) gets a working input by supplying only a strategy, without copying Behavior code.
- Parsing and formatting allocate nothing per frame (ADR-0005).
