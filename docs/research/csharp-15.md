# C# 15 and .NET 11 for Gooey

- **Date:** 2026-11-28
- **Compiler used for verification:** .NET SDK `11.0.100-rc.1.26425.128`. This is **RC1, not GA**. Runtime reported `11.0.0`. Every "Verified on RC1" line below means this SDK, a `net11.0` console project with `<LangVersion>latest</LangVersion>`, built in Release, run on CoreCLR, and also published with `PublishAot=true` for `win-x64` and run as a native executable.
- **Status of sources:** The first-party sources agree and describe the GA release. "What's new in C# 15" on Learn is dated 2026-11-10 (updated 2026-11-19) [1]. The ".NET 11 runtime" page says it "was last updated for the general availability (GA) release" [8]. The "Announcing .NET 11" post is dated 2026-11-10 [10]. No cached page still calls the shipped features preview. The only conflict is about Runtime Async (see the .NET 11 section): the announcement still calls it preview, and the runtime page drops the `EnablePreviewFeatures` requirement. Where they differ, this note follows the announcement because it is the newest source.
- **About the code samples:** The Gooey-style samples in each section show how the features would look in Gooey and use Gooey type names that don't exist yet. The RC1 verification ran equivalent minimal samples in the scratch project listed at the end.
- **Not checked:** a NativeAOT build on the GA SDK. RC1 restore printed `NU1903` for the package `Microsoft.DotNet.ILCompiler 11.0.0-rc.1.26425.128` ("known high severity vulnerability", GHSA-p3jp-9v83-76w9). Move to the GA SDK before AOT work.

## Feature list

C# 15 shipped these seven features, according to Learn [1]. The roslyn "Language Feature Status" C# 15.0 table lists the same set, plus `ExtendedLayoutAttribute` [2]:

| Feature | Status in .NET 11 | Compiled and ran on RC1 |
|---|---|---|
| Union types | GA, C# 15 | yes |
| Closed hierarchies | GA, C# 15 | yes |
| Extension indexers | GA, C# 15 | yes |
| Collection expression arguments | GA, C# 15 | yes |
| Labeled `break` and `continue` | GA, C# 15 | yes |
| Non-virtual static interface members on older runtimes | GA, C# 15 | yes (on net11.0, where it was already allowed) |
| Memory safety ("unsafe evolution") | **Preview only**: needs `LangVersion=preview`, and the new rules also need the `updated-memory-safety-rules` feature flag | yes, with `preview` |

These items did **not** ship in C# 15. They remain in roslyn's "Working Set" as "In progress" [2]: dictionary expressions, null-conditional `await`, chained relational comparison, target-typed static member access, relaxed modifier ordering, compound assignment in initializers, extension members on typeless receivers, extension constants, and type parameter inference from constraints. Do not use them.

---

## Union types

**What it is.** `union U(A, B, C);` declares a type whose value is exactly one of the listed *case types*. Each case type converts implicitly to the union. A `switch` is exhaustive once it handles every case type [1][3].

**Semantics that matter here** [3][4]:
- The compiler lowers a `union` declaration to a **plain `struct`** (not a record struct). The struct has `[System.Runtime.CompilerServices.Union]`, implements `IUnion`, has one public constructor per case type, and has a `public object? Value { get; }` property.
- **Value-type cases are boxed.** Learn says: "When a case type is a value type (like `int`), a union declaration boxes the value and stores it as a single `object?` reference" [3]. The spec gives compactness as the reason [4].
- A union body can have methods and computed properties. It can't have instance fields, auto-properties, field-like events, or public single-parameter constructors. Any constructor you declare must chain to a generated one with `this(...)` [3].
- Type patterns test the *contents* (`Value`). `var`, `_` and untyped property patterns apply to the union instance itself [3].
- `default(U)` has `Value == null`. If every case type is non-nullable, the compiler does **not** warn when the `null` arm is missing, and the switch then throws `SwitchExpressionException` on a default union [3]. Unions stored in arrays start out default, so always write a `null` arm.
- `UnionAttribute` and `IUnion` live in `System.Runtime.CompilerServices`. ".NET 11 runtime includes these types" [3]. On older targets the spec says you must define them yourself [4]. In practice this means **net11.0** for Gooey.

**Custom unions.** Any struct or class marked `[Union]` that follows the "basic union pattern" (single-parameter public constructors plus `object? Value`) is a union. It gets the same conversions and exhaustiveness checks [3]. Add the **non-boxing access pattern** (`bool HasValue` plus one `bool TryGetValue(out T)` per case) and the compiler calls `TryGetValue` for type patterns instead of reading `Value`. Learn says this avoids "boxing for value-type cases" [3]. A *union member provider* (a nested `IUnionMembers` interface with static `Create` methods) lets a union keep its constructors private [3].

**Measured on RC1** (1,000,000 events of three `readonly record struct` cases, 8 to 12 bytes each, warmed up, measured with `GC.GetAllocatedBytesForCurrentThread`, identical results on CoreCLR and NativeAOT):

| | Generated `union InputEvent(PointerMove, KeyPress, Wheel)` | Hand-written `[Union]` struct with tag and `TryGetValue` |
|---|---|---|
| `Unsafe.SizeOf` | **8 B** (one object reference) | 20 B (tag plus the three payloads one after another, no overlap) |
| Creating 1M values | **24,000,016 B, about 24 B per event** (a box each) | **0 B** |
| Matching 1M values in a `switch` | 0 B | 0 B |
| Reflection shape | `[Union]`, implements `IUnion`, members: 3 constructors, `Value`, `object <Value>k__BackingField`. **No `HasValue` or `TryGetValue` are generated.** | as written |

Reading a generated union is free: unboxing does not allocate. **Creating one from a struct case allocates a heap box every time.** For Gooey this breaks the zero-allocation frame rule (ADR-0005) on any path that creates Input Events per frame. Even when nothing allocates, the generated union stores an object reference, so an array of them is something the GC must scan.

**Exhaustiveness check, verified.** When a `Wheel` arm is missing, RC1 reports: `warning CS8509: The switch expression does not handle all possible values of its input type (it is not exhaustive). For example, the pattern 'Cs15.Wheel' is not covered.` Gooey builds with warnings as errors, so this check is enforced at build time.

**NativeAOT and trimming.** The published binary produced no IL2xxx or IL3xxx warnings, and its numbers matched CoreCLR. Lowering is ordinary structs, constructors and type checks, with no reflection.

```csharp
namespace Gooey.Input;

/// Hand-written union: no boxing on create, compiler still checks exhaustiveness.
[System.Runtime.CompilerServices.Union]
public readonly struct InputEvent : System.Runtime.CompilerServices.IUnion
{
    private readonly InputEventKind _kind;
    private readonly PointerMove _pointerMove;
    private readonly KeyPress _keyPress;

    public InputEvent(PointerMove value) { _kind = InputEventKind.PointerMove; _pointerMove = value; }
    public InputEvent(KeyPress value) { _kind = InputEventKind.KeyPress; _keyPress = value; }

    public object? Value => _kind switch
    {
        InputEventKind.PointerMove => _pointerMove,
        InputEventKind.KeyPress => _keyPress,
        _ => null,
    };

    public bool HasValue => _kind != InputEventKind.None;

    public bool TryGetValue(out PointerMove value) { value = _pointerMove; return _kind == InputEventKind.PointerMove; }
    public bool TryGetValue(out KeyPress value) { value = _keyPress; return _kind == InputEventKind.KeyPress; }
}
```

**Use in Gooey:** Represent **Input Events** as a hand-written `[Union]` struct with the non-boxing pattern, ideally generated by a Gooey source generator from a list of case structs. Behaviors and Interceptors then `switch` on it with compiler-checked exhaustiveness and no boxing. Use the generated `union` keyword only off the hot path, for example a Command's result or a Style builder input, or when every case is a reference type.

---

## Closed hierarchies

**What it is.** The `closed` modifier on a class (records included) restricts *direct* subclasses to the declaring assembly and module. A `switch` that handles every direct subclass is exhaustive without a `_` arm [1][5].

**Rules** [5]:
- `closed` implies `abstract`. It can't be combined with `sealed`, `static` or an explicit `abstract`.
- Classes only (including `record class`). Not structs or interfaces.
- The restriction is not transitive. A non-sealed subclass can be extended from other assemblies, so mark intermediate classes `closed` or `sealed`.
- A generic subclass must use all of its type parameters in its base type (`Constant<U> : Tree<int>` is an error).
- A type parameter constrained to a closed class gets the same exhaustiveness checks.
- A nullable input also needs a `null` arm.

**Performance.** These are classes, so every instance is a heap allocation, and matching is ordinary type testing. Exhaustiveness costs nothing at run time. RC1 emits `IsClosedTypeAttribute` on the base class (seen with reflection) and marks it `abstract`. No runtime support beyond that was observed. The NativeAOT build ran correctly with no trim warnings.

**Verified on RC1:** yes. Leaving out the `Copy` arm gives `warning CS8509: ... For example, the pattern 'Cs15.Copy' is not covered.`

```csharp
namespace Gooey.Commands;

public closed record class CommandResult;
public sealed record class Executed : CommandResult;
public sealed record class Disabled(string Reason) : CommandResult;

public static class CommandResults
{
    public static bool Succeeded(CommandResult result) => result switch
    {
        Executed => true,
        Disabled => false,
    };
}
```

**Use in Gooey:** Use closed hierarchies for reference-type sets that are created rarely: **Command** results, **Extension** registration descriptors, and the node types Style and Token builders produce while a Style builder runs (once, never per frame, per ADR-0005). Do not use them for Input Events or per-Element data, because every instance is a heap object. That would conflict with ADR-0003 and ADR-0005.

---

## Extension indexers

**What it is.** C# 14 added `extension` blocks. C# 15 lets those blocks declare indexers. The block must name its receiver parameter because indexers are instance members [1].

**Performance and AOT.** These are static methods underneath, so there is no dispatch or allocation cost. RC1 accepts a **`ref`-returning** extension indexer, which allows writes into storage arrays without copying (verified: `store[new ElementId(3)] = 42f` wrote through). It also worked under NativeAOT.

**Verified on RC1:** yes.

```csharp
namespace Gooey.Elements;

public static class LayoutStoreExtensions
{
    extension(LayoutStore store)
    {
        public ref ElementLayout this[ElementId id] => ref store.Layouts[id.Index];
    }
}
```

**Use in Gooey:** With data-oriented **Element** storage (ADR-0003), index storage by a typed `ElementId` (`layouts[id].Width = 10`) without putting the indexer on the storage type itself. Extensions can add typed indexers over Gooey storage in the same way.

---

## Collection expression arguments

**What it is.** A `with(...)` element, which must come first in a collection expression, passes arguments to the target's constructor or to a `[CollectionBuilder]` `Create` method. In the `Create` case the arguments go before the `ReadOnlySpan<T>` parameter [1][6].

**Restrictions** [6]:
- `with(...)` must be first and its arguments can't be `dynamic`.
- **Not supported for arrays, `Span<T>` or `ReadOnlySpan<T>`.**
- Overload resolution for an enclosing call ignores the arguments. That can cause CS0121 (ambiguous call) and CS0411 (type arguments can't be inferred).
- Interface targets: `IList<T>` and `ICollection<T>` accept `()` or `(int capacity)`. `IEnumerable<T>` and the read-only interfaces accept only `()`.

**Performance.** You can now presize lists and set comparers inside collection expressions, which avoids regrowth. Spans can't use it. As before, a span-targeted collection expression "might be stack allocated" [6].

**Verified on RC1:** yes. `[with(capacity: n * 2), 1, 2, 3]` produced `Capacity == 20` for `n = 10`, and `[with(StringComparer.OrdinalIgnoreCase), "a", "A"]` produced a set with one element.

```csharp
namespace Gooey.Theming;

public sealed class TokenTable
{
    private readonly Dictionary<string, int> _indexByName;

    public TokenTable(int count) => _indexByName = new(count, StringComparer.Ordinal);

    public static List<TokenId> CreateList(int expected) => [with(capacity: expected)];
}
```

**Use in Gooey:** Presize lists and set comparers when Style builders run and when a **Theme** is loaded, for example a list of **Token** ids or a case-insensitive set of **Command** names. Do not use this on frame paths. Those must use pooled or preallocated storage either way.

---

## Labeled `break` and `continue`

**What it is.** `break label;` and `continue label;` target an enclosing labeled loop (`for`, `foreach`, `while`, `do`) or `switch`. `continue` can't target a `switch`. A jump out of a `try` runs the `finally` blocks, and a `break` can't leave a `finally` block [1][7]. The IDE0410 analyzer suggests replacing flag variables and `goto` with labeled jumps [1].

**Performance.** Pure control flow, the same as `goto`. No cost.

**Verified on RC1:** yes. Both `continue outer` and `break outer` behaved as specified.

```csharp
namespace Gooey.Layout;

public static class HitTester
{
    public static int FindFirstHit(ReadOnlySpan<ElementBounds> layers, float x, float y)
    {
        var hit = -1;

        layers: for (var layer = layers.Length - 1; layer >= 0; layer--)
        {
            foreach (var clip in layers[layer].Clips)
            {
                if (!clip.Contains(x, y))
                    continue layers;
            }

            hit = layer;
            break layers;
        }

        return hit;
    }
}
```

**Use in Gooey:** In hit testing and the layout and render walks over Element arrays, use labeled jumps instead of flag variables or `goto`.

---

## Non-virtual static interface members on older runtimes

**What it is.** Non-virtual static interface members (for example `public static double ToMeters(double cm) => cm / 100;`) now compile even when the target runtime lacks default-interface support. Instance default implementations, `static abstract`/`static virtual` members and `protected` members still need runtime support [1].

**Verified on RC1:** yes, but only on net11.0, where such members were already allowed.

**Use in Gooey:** Not relevant, because Gooey targets only net11.0 (and later net12.0, ADR-0001).

---

## Memory safety (preview)

**What it is** [1]:
- Under `LangVersion=preview`, these no longer need an `unsafe` context: declaring pointer types, `&x`, `fixed`, converting `stackalloc` to a pointer, and `sizeof` on any unmanaged type.
- Dereferencing (`*p`, `p->m`, `p[i]`) and calling a function pointer still need `unsafe`.
- A new `unsafe(expression)` form gives one expression an unsafe context.
- With the `updated-memory-safety-rules` feature flag, `unsafe` on a member makes it *requires-unsafe*: callers must be in an unsafe context. A `safe` contextual keyword also exists for `extern` members and for fields in explicit-layout types.
- It needs `AllowUnsafeBlocks`.

**Verified on RC1 (separate project with `LangVersion=preview`):**
- Pointer declaration, `&`, `fixed`, `sizeof(Vector2)`, and `unsafe(*pointer)` all compiled and ran.
- Dereferencing without `unsafe`: `error CS9360: This operation may only be used in an unsafe context`.
- The same pointer code with `LangVersion=15`: `error CS0214: Pointers and fixed size buffers may only be used in an unsafe context`. The relaxations really are preview-only.
- With `<Features>updated-memory-safety-rules</Features>`, calling an `unsafe` method from safe code gives `error CS9362: 'Native.Read()' must be used in an unsafe context because it is marked as 'unsafe'`. Wrapping the call as `unsafe(Native.Read())` compiled.
- Under the updated rules, a `*p` dereference inside a method marked `unsafe` **still** reported CS9360. The body needed its own `unsafe { }` block, which matches the Learn sample [1]. The `unsafe` modifier now marks what callers must do and no longer makes the body unsafe.

**Use in Gooey:** **Do not adopt yet.** It is a preview language version and the rules will change over several releases [1]. Keep native interop for the GPU renderer and windowing (ADR-0002) in explicit `unsafe` blocks under C# 15. Revisit this for .NET 12.

---

## C# 14 features Gooey should also use

All of these are GA since .NET 10, according to Learn [9] and the roslyn status table [2]. All compiled and ran on RC1 under NativeAOT (one combined sample).

- **Extension members** [9]: `extension(T receiver) { ... }` blocks that hold extension properties, methods and operators, and `extension(T) { ... }` blocks for static extension members. Use them in Gooey to add **Component**-specific builder properties and to let **Extensions** add members to core types without inheritance. Verified on RC1: yes (an `IsSingle` property on `ReadOnlySpan<T>` and a static `ReadOnlySpan<int>.Zero`).
- **`field` keyword** [9]: `set => field = value ?? throw ...;`. It removes hand-written backing fields from validated properties. This avoids `_camelCase` boilerplate on public API types such as Component builders. Verified on RC1: yes.
- **Null-conditional assignment** [9]: `node?.Name = x;` works with `=` and compound assignment. `++` and `--` are not allowed. The right side is evaluated only when the receiver is not null. Use it for optional Slot or parent wiring. Verified on RC1: yes.
- **Implicit span conversions** [9]: `T[]` converts implicitly to `Span<T>` and `ReadOnlySpan<T>`, including as extension receivers and during generic inference. Write Element-array APIs that take `ReadOnlySpan<T>`. Verified on RC1: yes (an `int[]` passed to a `ReadOnlySpan<int>` parameter).
- **Partial constructors and events** [9]: each has exactly one defining and one implementing declaration, and only the implementing constructor may call `this()` or `base()`. These are the hooks Gooey's **source generators** need, because NativeAOT means no runtime reflection (ADR-0001, ADR-0006): the user declares `partial` and the generator implements it. Verified on RC1: yes.
- **User-defined compound assignment** [9]: an instance `void operator +=(T other)` that changes the value in place. RC1 accepted `public void operator +=(Vec2 other)` on a mutable struct. Use it for in-place math on value types in layout and render code (rectangles, vectors, damage regions). It avoids the copy that `a = a + b` makes for large structs. Verified on RC1: yes.
- Also in C# 14: `nameof(List<>)`, and modifiers such as `ref`, `out` and `scoped` on lambda parameters without types [9].

---

## .NET 11 runtime and library changes relevant to Gooey

- **Minimum hardware** [8]: x86-64-v2 is now the baseline (SSE4.2, POPCNT). The ReadyToRun target on Windows and Linux is x86-64-v3 (AVX2, FMA). On Windows Arm64, LSE is now required. NativeAOT code can assume SSE4.2 without runtime checks.
- **JIT** [8][11]:
  - More bounds-check elimination: `i + cns < len`, `^1`, `!span.IsEmpty && span[0]`, `Slice`, and loops with `!=` conditions.
  - Redundant branch removal and folding of `x is 0 or 1 or ...`.
  - Devirtualization of generic virtual methods and of default interface methods on generic interfaces, extended to NativeAOT by dotnet/runtime#130202.
  - More escape analysis that removes allocations: boxed `Nullable<T>`, enumerators of `IEnumerable<T>` held in fields, and `EqualityComparer<T>.Default.Equals` on an exposed receiver [11].
  - None of these escape-analysis items cover C# 15 union boxing. Toub's post does not mention unions [11]. The RC1 measurement above (24 B per created struct case) shows the JIT does **not** remove that box when the union is stored in an array.
- **NativeAOT** [8][10]: interface calls go through a shared dispatch helper (smaller call sites, better throughput), and generic virtual methods use the same dispatch cells. `Assembly.GetCallingAssembly()` works when stack trace data is present.
- **GC** [11]:
  - Cheaper write barriers for array stores and whole-struct copies (dotnet/runtime#126547, #128238, #128542).
  - Dependent handles are aged, so gen0 skips old ones (dotnet/runtime#78746: 1.522 ms to 255.5 µs with 100k handles).
  - Struct arrays that hold references, such as generated unions, still pay these barriers. Ref-free unmanaged structs do not.
  - The .NET 11 announcement does not discuss GC changes [10].
  - Not found in first-party sources: any DATAS or regions change in .NET 11.
- **Threading** [11]: `Monitor` keeps its condition variable on the lock (dotnet/runtime#129083, ping-pong 4.194 µs to 3.517 µs). Unneeded `volatile` was removed. Thread-pool overhead for small work items is lower. The **`System.Threading.Lock`** type that AGENTS.md already uses dates from .NET 9 / C# 13, and Toub's post does not mention a .NET 11 change to it.
- **SIMD** [8][11]:
  - New lane APIs on `Vector64/128/256/512<T>` and `Vector<T>`: `CreateGeometricSequence`, `CreateAlternatingSequence`, `CreateHarmonicSequence`, `Zip`, `Unzip`, `UnzipEven`/`UnzipOdd`, `Concat*` and `Reverse`.
  - Hardware FP16 for `Half`, a faster `Vector128.Dot` and `Quaternion.Dot` on AVX, and a vectorized `Matrix4x4.GetDeterminant`.
  - User structs bitcast to SIMD types stay in registers (dotnet/runtime#129563).
  - These help vertex and instance packing and glyph-atlas work in the renderer.
- **Spans and text** [11][12]:
  - `Span<T>.Sort` with a struct comparer doesn't box (dotnet/runtime#116109).
  - `span[start..]` compiles to a single-argument `Slice`.
  - New `Utf8`/`Utf16.IndexOfInvalidSubsequence` and `Utf16.IsValid`.
  - `Rune` overloads on `string`, and `TextInfo.ToUpper(Rune)`/`ToLower(Rune)`.
  - These are useful for text input, IME composition and text shaping.
- **Delegates** [11]: CoreCLR delegates are 8 bytes smaller (64 B to 56 B for a closed instance delegate). On NativeAOT the delegate fields were reordered.
- **Runtime Async** [8][10][11]:
  - Opt-in with `<Features>runtime-async=on</Features>`. It supports NativeAOT.
  - A synchronously completing two-level chain went from 144 B allocated to 0 B [11].
  - The announcement still calls it preview [10], and Toub hopes it becomes the default in .NET 12 [11].
- **Interop:** neither Toub's post nor the .NET 11 runtime and library pages announce changes to `LibraryImport` or function pointers. The only related item is a fix that makes array marshalling to native code produce correct values [8]. Unverified: anything beyond that.

---

## Recommendations

**Adopt now**

1. **Exhaustiveness via `[Union]`, storage hand-written.** Make **Input Event** a hand-written (or source-generated) `[Union]` struct with `HasValue` and `TryGetValue`. Measured on RC1, it allocates 0 B to create and 0 B to match, the compiler checks exhaustiveness (CS8509 becomes an error under warnings-as-errors), and it is clean under NativeAOT. A Gooey source generator could emit this struct from `[InputEventCase]` structs, which keeps ADR-0001's source-generator-only rule.
2. **`closed` record hierarchies** for reference-type results created rarely: **Command** results and Extension descriptors, Style and Token builder ASTs.
3. **Extension indexers with `ref` returns** over Element storage, keyed by a typed `ElementId`.
4. **Labeled `break`/`continue`** in tree walks for hit testing, layout and rendering.
5. **Collection expression arguments** when Style builders run and when a Theme loads (capacity, comparers).
6. **C# 14 set:**
   - extension members for Component builder APIs;
   - partial constructors and events as source-generator hooks;
   - `field` in API-facing properties;
   - null-conditional assignment;
   - span-first APIs;
   - instance compound operators (`+=`) on geometry structs.
7. **Build settings:** Leave `LangVersion` at `latest`, which means C# 15 on net11.0 [1]. Do **not** set `preview`.

**Avoid on hot paths (any code that runs per frame, per ADR-0005)**

- **The `union` keyword with value-type cases.** Each conversion boxes (about 24 B per small struct, measured). The zero-allocation CI test would catch it, but only after the code is written. Even with only reference cases, the 8-byte `object` field makes arrays of unions GC-scanned and adds write barriers on every store.
- **Closed-hierarchy instances** created per frame or per Input Event. Each is a heap allocation.
- **Collection expressions that target `List<T>`, `HashSet<T>` or interfaces** in frame code. They allocate whatever `with(...)` you pass.
- **The memory safety preview.** It is preview-only (`CS0214` under `LangVersion=15`), and the rules are still changing.
- **Runtime Async** in shipped builds until it leaves preview. Gooey's frame loop should not depend on async at all.

**Follow-ups**

- Repeat the allocation measurement and the AOT publish on the GA SDK, which also clears the RC1 `NU1903` ILCompiler advisory.
- Write an ADR on the Input Event representation (a generated union struct with the non-boxing pattern), replacing the open line in ADR-0001 ("C# 15 union types and closed hierarchies are available for Input Events").

---

## Sources

1. What's new in C# 15, Microsoft Learn (ms.date 2026-11-10): https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15
2. dotnet/roslyn, Language Feature Status: https://github.com/dotnet/roslyn/blob/main/docs/Language%20Feature%20Status.md
3. Union types, C# reference, Microsoft Learn (ms.date 2026-10-19): https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union
4. Unions feature specification, dotnet/csharplang: https://github.com/dotnet/csharplang/blob/main/proposals/csharp-15.0/unions.md
5. `closed` modifier, C# reference, Microsoft Learn: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/closed
6. Collection expressions, C# reference (collection expression arguments section): https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions
7. Labeled break and continue specification, dotnet/csharplang: https://github.com/dotnet/csharplang/blob/main/proposals/csharp-15.0/labeled-break-continue.md
8. What's new in .NET 11 runtime, Microsoft Learn (GA, ms.date 2026-11-10): https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/runtime
9. What's new in C# 14, Microsoft Learn: https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14
10. Announcing .NET 11, .NET Blog, 2026-11-10: https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/
11. Stephen Toub, Performance Improvements in .NET 11, .NET Blog, 2026-09-15: https://devblogs.microsoft.com/dotnet/performance-improvements-in-net-11/
12. What's new in .NET 11 libraries, Microsoft Learn (GA, ms.date 2026-11-10): https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/libraries

The samples were verified in a throwaway console project outside the repo, which has since been deleted: one targeting net11.0 with `LangVersion=latest` for the released features, and one with `LangVersion=preview` for memory safety. To check a result again, recreate a project with the same settings and paste in the sample from the feature's section.
