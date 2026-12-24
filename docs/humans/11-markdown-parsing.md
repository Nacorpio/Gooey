# Markdown parsing

`Gooey.Markdown` holds the Markdown Parser. It reads CommonMark blocks as text streams in, so a chat that shows a model's answer token by token re-parses one block, not the whole message. It needs no window and no other Gooey package.

> **Status.** The block parser is built and tested. Inline syntax, GitHub Flavored Markdown extensions and the Markdown View are planned (`docs/specs/markdown/`).

## How a token travels

```mermaid
flowchart LR
    T[Token from the model] --> A["Append(text)"]
    A --> L{Line ending?}
    L -- no --> P[PendingText]
    L -- yes --> S[Open blocks claim the line]
    S --> C[Closed blocks are final]
    S --> O[Open blocks grow]
```

The parser keeps the stack of open blocks between calls. A line first goes to the open blocks, outermost first: each one says whether the line continues it. The blocks that do not continue are closed; then the rest of the line may start new blocks, or becomes text of the deepest open block. Text that has not reached a line ending yet is in `PendingText`, and a view shows it after the last open block.

## What a block promises

- A `MarkdownBlock` is created when its first line arrives and keeps the same object for good, so a view can keep one Element per block.
- While `IsClosed` is `false`, the block can grow. Once it is `true`, nothing about the block changes, including its `Text` string.
- A setext underline turns the open paragraph above it into a heading in place, so identity survives.
- A paragraph that holds only link reference definitions is removed from its parent when it closes; its definitions are in `Definitions`.
- Appending to an open block whose buffer has room allocates nothing, whether the token ends a line or not. Opening a block (one object and a buffer), closing it (the final `Text` string) and growing a buffer allocate, because a block keeps its identity. `Content` and `PendingText` are spans and allocate nothing; `Text` on an open block builds a new string each time.

## Example

```csharp
var parser = new MarkdownParser();

parser.Append("# Title\n\nStreaming par");   // the heading is closed, "Streaming par" is pending
parser.Append("agraph\n\n- one\n- two\n");   // the paragraph is closed, the list is open
parser.Complete();                          // the list is closed

foreach (var block in parser.Blocks)
    Console.WriteLine($"{block.Kind}: {block.Text}");
```

## Where it stops

The parser returns blocks with raw text. Emphasis, links, code spans and entities are not parsed yet, and a fenced block's info string and a link definition keep their entities as written. Link labels are folded with a simple invariant case mapping, not full Unicode case folding.

CI publishes `samples/Gooey.Markdown.Smoke` under NativeAOT and runs it: it checks the one-piece and one-character parses against each other and that streaming allocates nothing.

The CommonMark examples are in `tests/Gooey.Tests/Markdown/`. The block structure of 584 of the 655 is compared with the specification, the rest holding HTML blocks or raw HTML; 255 of them are compared in full, including paragraph text. The tests check that parsing in one piece, in two pieces split at every position, and one character at a time give the same tree.
