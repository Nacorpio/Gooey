# 04: Choose the syntax highlighter

Status: ready-for-agent
Type: research
Blocked by: None (can start immediately)

**What to build:** an answer to the spec's open question: highlight code blocks with our own grammar-based highlighter, TextMate grammars, or tree-sitter (a native incremental parser with compiled grammars)? The answer is the default `ISyntaxHighlighter` for Markdown code blocks and the Code Editor (`docs/specs/code-and-text-views/spec.md`).

- [ ] Compare all three on: NativeAOT support (including regular expressions, since TextMate grammars use Oniguruma syntax), highlighting speed and allocations on a large code block, incremental re-highlighting of a block that is still streaming, language coverage, and grammar licensing.
- [ ] Probe the most promising option with a throwaway app outside the repo, highlighting C#, Python, TypeScript, JSON and shell under NativeAOT.
- [ ] Record the results under `## Answer` in this file, ending with a recommendation and the languages to support first.
