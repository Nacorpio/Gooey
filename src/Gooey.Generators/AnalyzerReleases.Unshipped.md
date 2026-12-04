; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
GOOEY0001 | Gooey.Commands | Error | CommandGenerator: a Command without a Command Risk
GOOEY0002 | Gooey.Commands | Error | CommandGenerator: two Commands with the same name
GOOEY0003 | Gooey.Commands | Error | CommandGenerator: a Command that is not a top-level, non-generic partial record
GOOEY0004 | Gooey.Commands | Error | CommandGenerator: a Command without an XML summary
GOOEY0101 | Gooey.Bindings | Error | BindingGenerator: a bound property without a set accessor that is not init-only
GOOEY0102 | Gooey.Bindings | Error | BindingGenerator: a bound property that is static, an indexer or an explicit interface implementation
GOOEY0103 | Gooey.Bindings | Error | BindingGenerator: a bound property outside a top-level, non-generic partial type
GOOEY0104 | Gooey.Bindings | Error | BindingGenerator: a bound property of a type that does not convert implicitly to Element
GOOEY0105 | Gooey.Bindings | Error | BindingGenerator: a bound property of a struct that is not readonly
GOOEY0106 | Gooey.Bindings | Error | BindingGenerator: a bound property of a type no Signal can hold
