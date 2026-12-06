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

## When layout runs

A change invalidates the layout of the parent and of each ancestor whose size can depend on it, and stops at the first Element whose size cannot: the window, a Text, an Element with both sizes given, or a child of an Element without a layout. The pass before a frame starts there. Each Element keeps its two latest measurements, and its layout is not asked to arrange again unless it was invalidated or got another size. Reading where an Element is runs the pending pass at once.

Two rules follow, and layouts must respect them. `Arrange` cannot rely on `Measure` having run, because an Element whose size is already decided is not measured. A layout may not change the window while it runs; the attempt throws.

## Virtualization

Virtualization (ADR-0019) is not built yet. It fits because a layout never holds children, only a count and an index:

- A virtualizing container reports the number of items as `LayoutChildren.Count`, and the framework mounts the child of an item when the layout first reads that index. Children that a pass does not read are unmounted and their storage reused. A layout that reads every index gets every item, so only a virtualizing layout is cheap on such a container.
- Mounting inside a pass is the framework's own change, so it must lift the rule above for that one subtree, and shape its Texts before the layout measures them.
- What a virtualizing layout needs beyond sizes (the visible range of the scrolling ancestor, the anchor that keeps the view still) arrives as new members of `LayoutChildren`. Adding members breaks no existing layout (ADR-0023).
- Estimated and measured item sizes are state of the layout instance.

Ticket 30 confirms or revises this section.

## What later layout work adds

- **Flexbox** (built): `FlexLayout` reads its per-child values (grow, shrink, basis, margin, align-self, smallest and largest sizes) as layout properties, and is written on this protocol alone. A flow direction mirrors start in the one place that maps it, `ElementStore.Arrange`, per parent, so layouts and their tests never see a side of the screen. Flexbox needed one addition: `LayoutChild.MeasureContent`, the size an item wants from what it holds whatever size the app gave it along an axis, which CSS uses for the automatic smallest size of an item. The shape held; no existing layout changed.
- **Wrapping Text**: a Text answers `Measure` from the width in the constraints; the protocol does not change.
- **Positioning and stacking**: absolute and fixed children are left out of the `LayoutChildren` of their parent's layout and placed afterwards.
- **Scrolling**: the content is measured with no limit along the scroll axis, and the offset moves it without measuring or arranging it again.

## Considered Options

- **Virtual methods on an Element subclass** (WPF, Avalonia): Elements are handles into arrays, not objects (ADR-0003), and a layout as its own object can be shared and replaced.
- **A list of child objects passed to the layout**: simple, but it needs all children to exist, which rules out virtualization, and it allocates.
- **A separate virtualization interface**: layouts would come in two kinds that cannot be exchanged, and ADR-0019 asks for virtualization inside the protocol.
- **Layout writes the app's `Bounds`**: the app could not read back what it asked for, and removing a layout could not restore it.

## Consequences

- The protocol is fixed before 1.0; it grows by adding members to its structs and default members to `ILayout`.
- The core keeps both the given and the actual rectangle of every Element, and the queue and child stack of a pass are sized with the store.
- An exception from a layout fails the frame it runs in after that frame is handed over, so the window stays usable.
