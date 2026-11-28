; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
GOOEY0001 | Gooey.Commands | Error | CommandGenerator: a Command without a Command Risk
GOOEY0002 | Gooey.Commands | Error | CommandGenerator: two Commands with the same name
GOOEY0003 | Gooey.Commands | Error | CommandGenerator: a Command that is not a top-level, non-generic partial record
GOOEY0004 | Gooey.Commands | Error | CommandGenerator: a Command without an XML summary
