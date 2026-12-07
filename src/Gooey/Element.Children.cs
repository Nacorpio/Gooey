namespace Gooey;

/// <content>Groups, moving among siblings, and the children of Signal Collections.</content>
public readonly partial struct Element
{
    /// <summary>Gets whether the Element was removed, by itself or with an Element above it.</summary>
    public bool IsRemoved => !_window.Elements.IsAlive(_id);

    /// <summary>Adds a Group as the last child of the Element: an Element that draws nothing and only holds children.</summary>
    /// <returns>The new Group.</returns>
    /// <remarks>
    /// <para>
    /// Use a Group to keep Elements together, so they can be moved or removed as one. It starts at the top-left corner of
    /// its parent, and setting its <see cref="Position"/> moves everything it holds.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// var toolbar = window.AddGroup();
    /// toolbar.AddBox(new Rect(0f, 0f, 32f, 32f), Color.White);
    /// toolbar.Position = new Point(8f, 8f); // Moves the Box with it.
    /// toolbar.Remove();
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public Element AddGroup() => _window.AddGroupTo(_id);

    /// <summary>Shows one child Component inside the Element for each item of a Signal Collection, in the order of the items.</summary>
    /// <typeparam name="TItem">The type of the items.</typeparam>
    /// <param name="items">The collection, created on the UI thread after the window, or after the thread's <see cref="FrameQueue"/>, so edits from other threads are queued.</param>
    /// <param name="component">The Component of one item, which takes the item as its props.</param>
    /// <returns>A new Group, the last child of the Element, that holds the children. Removing it unmounts them all and ends its subscription to <paramref name="items"/>.</returns>
    /// <remarks>
    /// <para>
    /// An inserted item mounts one child, a removed item unmounts one child, and a moved item moves its child without
    /// running it again. A replaced item unmounts its child and mounts one for the new item in the same place. No other
    /// child runs or is shaped again.
    /// </para>
    /// <para>
    /// A Component runs once, so a child does not see later changes inside its item. Keep what changes in Signals the
    /// item holds.
    /// </para>
    /// <para>
    /// The order of the items is the order the children are drawn in. Each child is placed from the top-left corner of the
    /// returned Group, at the position it was built with, unless the Group has a <see cref="Element.Layout"/>.
    /// </para>
    /// <para>
    /// A child whose Element is removed other than through <paramref name="items"/> stays away until its item is
    /// replaced. A child that throws while it is mounted leaves its item without a child.
    /// </para>
    /// <para>The returned Group holds only these children: add other Elements beside it, not inside it.</para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// static Element Row(ComponentSetup setup, Message message) =&gt;
    ///     setup.AddText(new Point(16f, message.Top), message.Body, new Font("Segoe UI", 14f), Color.Black);
    ///
    /// var messages = new SignalCollection&lt;Message&gt;();
    /// var list = window.MountEach(messages, Row);
    ///
    /// messages.Add(new Message(16f, "Hello"));
    /// </code>
    /// </example>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or <paramref name="component"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, a child Component did not add exactly one Element and return it, or the method is called from a thread other than the UI thread.</exception>
    public Element MountEach<TItem>(SignalCollection<TItem> items, Component<TItem> component) => _window.MountEachIn(_id, items, component);

    /// <summary>Shows one child Component inside the Element for each item of a Signal Collection, but builds only the children in view.</summary>
    /// <typeparam name="TItem">The type of the items.</typeparam>
    /// <param name="items">The collection. The Elements react to each insert, removal and move on their own.</param>
    /// <param name="component">The Component of one item, which binds what it adds to the Signals of its <see cref="VirtualItem{TItem}"/>.</param>
    /// <param name="layout">The layout of the returned Group, or <see langword="null"/> for a <see cref="VirtualListLayout"/>. It decides which items are built, by the indices it reads.</param>
    /// <returns>The Group that holds the children, with the layout.</returns>
    /// <remarks>
    /// <para>
    /// Only the items a layout reads become children, so a list of 100,000 items costs what the items in view cost. A child
    /// that scrolls out of view is kept, hidden, and shows another item when one scrolls in, so a Component runs only for
    /// as many children as are in view at once, and scrolling allocates nothing once they are built.
    /// </para>
    /// <para>
    /// Put the Group inside an Element that scrolls (<see cref="Overflow.Scroll"/>): the layout builds the items that are
    /// within its view. Without one, it builds those within the client area of the window.
    /// </para>
    /// <para>The returned Group holds only these children: add other Elements beside it, not inside it.</para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// static Element Row(ComponentSetup setup, VirtualItem&lt;Message&gt; item)
    /// {
    ///     var row = setup.AddBox(new Rect(0f, 0f, 0f, 24f), Color.White);
    ///     var text = row.AddText(new Point(8f, 4f), "", new Font("Segoe UI", 12f), Color.Black);
    ///     ((Element)text).Bind(item.Item, text, static (text, message) =&gt; text.Content = message.Body);
    ///
    ///     return row;
    /// }
    ///
    /// var scroller = window.AddBox(new Rect(0f, 0f, 400f, 600f), Color.White);
    /// scroller.Overflow = Overflow.Scroll;
    /// var list = scroller.MountVirtual(messages, Row);
    /// </code>
    /// </example>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or <paramref name="component"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, a child Component did not add exactly one Element and return it, or the method is called from a thread other than the UI thread.</exception>
    public Element MountVirtual<TItem>(SignalCollection<TItem> items, Component<VirtualItem<TItem>> component, IVirtualizingLayout? layout = null) => _window.MountVirtualIn(_id, items, component, layout);

    /// <summary>Moves the Element, with its subtree, to just before one of its siblings, without running any Component again.</summary>
    /// <param name="sibling">The sibling the Element is drawn just before afterwards. Moving an Element before itself does nothing.</param>
    /// <exception cref="ArgumentException"><paramref name="sibling"/> has another parent or belongs to another window.</exception>
    /// <exception cref="InvalidOperationException">Either Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public void MoveBefore(Element sibling)
    {
        if (!ReferenceEquals(_window, sibling._window))
            throw new ArgumentException("An Element can be moved only before one of its siblings.", nameof(sibling));

        _window.MoveElementBefore(_id, sibling._id);
    }

    /// <summary>Moves the Element, with its subtree, after all its siblings, without running any Component again.</summary>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public void MoveToEnd() => _window.MoveElementToEnd(_id);
}
