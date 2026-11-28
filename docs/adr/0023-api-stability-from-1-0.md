---
status: accepted
---

# The public API is stable from version 1.0

Until version 1.0, Gooey may break its API in any release: the author is the main user and the design is still moving. From 1.0, Gooey follows Semantic Versioning, and `Microsoft.CodeAnalysis.PublicApiAnalyzers` records the public API in files that every change to it must update, so no API change goes unnoticed in review.

## Consequences

- Names that apps and LLMs store or rely on are part of the public API: Command names (ADR-0010), Component names, properties and Style Variants (ADR-0013), and Token names (ADR-0014). After 1.0, renaming one is a major-version change and needs a deprecation period first, during which both names work.
- API shapes that are expensive to change, such as the logical directions of ADR-0019, must be right before 1.0 even where the feature behind them is not finished.
