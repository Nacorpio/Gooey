---
status: accepted
---

# Layout by measure and arrange, over children read by index

A layout is an object that implements `ILayout` and is assigned to a window or an Element. `Measure` answers how large the Element wants to be within `LayoutConstraints` (a smallest and a largest width and height, where the largest may be infinite). `Arrange` places each child in a `LayoutRect` measured from the Element's top and from its start. Both receive `LayoutChildren`, a ref struct that hands out `LayoutChild` views by index. The built-in `StackLayout` and every later built-in layout use this protocol alone (ADR-0004, ADR-0019).

## The shape

- **Layouts are shared, stateless values by default.** A layout is usually a record; assigning one equal to the present one changes nothing. A layout that depends on something the framework cannot see is invalidated with `Element.InvalidateLayout`. A layout that keeps state is a class with one instance for each Element.
- **Children are views, not objects.** `LayoutChildren` and `LayoutChild` live on the stack and read the struct-of-arrays store by index (ADR-0003), so a pass allocates nothing and boxes nothing.
- **Per-child values are layout properties.** A layout declares a static `LayoutProperty<T>` for each value it reads from a child, such as a column span. The window keeps one typed column per property. A new layout therefore needs no new field on `Element`.
- **Given and actual rectangles are separate.** `Bounds`, `Position` and `Origin` return what the app gave. `LayoutBounds`, `WindowPosition` and `Text.Bounds` return where the Element is. Under a parent layout the given position is ignored; removing the layout restores it.
- **A given width or height of `0` means no own size on that axis.** The Element then takes its natural size: a Text the whole pixels around its line, an Element with a layout what the layout measures, an Image its picture, and any other Element nothing.
- **Directions are logical.** The protocol says start, never left. One method of the core maps start to a side of the screen.
- **A Flow Direction mirrors a subtree.** `Window.FlowDirection` and `Element.FlowDirection` take `Inherited`, `Standard` or `Mirrored`, names that say no side of the screen. The core mirrors what a layout places, so layouts neither read the direction nor change, and a new direction arranges again without measuring.
- **Smallest sizes and padding are part of the protocol.** `ILayout.MeasureMinimum` (with `LayoutChild.MeasureMinimum`) says how small content can get along an axis, which `min-width: auto` of CSS needs; `ILayout.Padding` (with `LayoutChild.Padding`) says what room a layout keeps inside its Element, which a layout above must not take. Both have defaults, so a layout without them keeps working. Constraints cannot ask the first question, because the framework brings every answer within them.

## When layout runs

A change invalidates the layout of the parent and of each ancestor whose size can depend on it, and stops at the first Element whose size cannot: the window, a Text, an Element with both sizes given, or a child of an Element without a layout. The pass before a frame starts there. Each Element keeps its two latest measurements, and its layout is not asked to arrange again unless it was invalidated or got another size. Reading where an Element is runs the pending pass at once.

The core also keeps two smallest sizes for each axis of each Element. An Element that was asked for one passes a change on to its parent even when both its sizes are given, because the parent depends on its content.

Two rules follow, and layouts must respect them. `Arrange` cannot rely on `Measure` having run, because an Element whose size is already decided is not measured. A layout may not change the window while it runs; the attempt throws.

## Virtualization

Virtualization (ADR-0019) is not built yet. It fits because a layout never holds children, only a count and an index:

- A virtualizing container reports the number of items as `LayoutChildren.Count`, and the framework mounts the child of an item when the layout first reads that index. Children that a pass does not read are unmounted and their storage reused. A layout that reads every index gets every item, so only a virtualizing layout is cheap on such a container.
- Mounting inside a pass is the framework's own change, so it must lift the rule above for that one subtree, and shape its Texts before the layout measures them.
- What a virtualizing layout needs beyond sizes (the visible range of the scrolling ancestor, the anchor that keeps the view still) arrives as new members of `LayoutChildren`. Adding members breaks no existing layout (ADR-0023).
- Estimated and measured item sizes are state of the layout instance.

Ticket 30 confirms or revises this section.

## What later layout work adds

- **Flexbox** (built, ticket 26): `FlexLayout` is written on the protocol alone. Its per-child values (grow, shrink, basis, margin, self alignment, minimum and maximum sizes) are layout properties, and what a pass keeps about each child lives in an array per thread that only grows.
- **Wrapping Text**: a Text answers `Measure` from the width in the constraints, and `MeasureMinimum` with its longest word.
- **Positioning and stacking** (built, ticket 28): absolute and fixed children are left out of the `LayoutChildren` of their parent's layout and placed afterwards, by offsets in logical directions within their nearest positioned ancestor (the window for fixed). A relative child is laid out as usual and shifted by its offsets. Layouts see none of this. The draw list follows the stacking contexts of CSS when any Element is positioned or has a z-index, and tree order otherwise, so a window that uses neither pays nothing.
- **Clipping, scrolling and sticky positioning** (built, ticket 29): an Element with `Overflow` of `Clip` or `Scroll` adds a clip region to the draw list, which each quad, Glyph Run and Image quad below it names. A scrolling Element keeps its children where layout put them: the offset is applied when the draw list is written, so scrolling measures and arranges nothing. The offset is kept in logical directions, from the start edge, and limited to the content, which is the extent of the children. The layout of a scrolling Element arranges in the size of its viewport, as in CSS, so a child that must not shrink below its content says so with its smallest size. A sticky Element is laid out as a static one and held in view by the same walk.

## Considered Options

- **Virtual methods on an Element subclass** (WPF, Avalonia): Elements are handles into arrays, not objects (ADR-0003), and a layout as its own object can be shared and replaced.
- **A list of child objects passed to the layout**: simple, but it needs all children to exist, which rules out virtualization, and it allocates.
- **A separate virtualization interface**: layouts would come in two kinds that cannot be exchanged, and ADR-0019 asks for virtualization inside the protocol.
- **Layout writes the app's `Bounds`**: the app could not read back what it asked for, and removing a layout could not restore it.

## Consequences

- The protocol is fixed before 1.0; it grows by adding members to its structs and default members to `ILayout`.
- The core keeps both the given and the actual rectangle of every Element, and the queue and child stack of a pass are sized with the store.
- An exception from a layout fails the frame it runs in after that frame is handed over, so the window stays usable.
