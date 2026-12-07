namespace Gooey;

/// <summary>The item a virtualized Component shows: its value and its place, as Signals the framework writes when the Component is reused for another item.</summary>
/// <typeparam name="TItem">The type of the items.</typeparam>
/// <remarks>
/// <para>
/// A Component runs once, and a virtualized list reuses what it built for the items that scroll in. A Component therefore
/// binds the Elements it adds to <see cref="Item"/> and <see cref="Index"/> instead of reading them once.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// static Element Row(ComponentSetup setup, VirtualItem&lt;Message&gt; item)
/// {
///     var box = setup.AddBox(new Rect(0f, 0f, 0f, 24f), Color.White);
///     var text = box.AddText(new Point(8f, 4f), "", new Font("Segoe UI", 12f), Color.Black);
///     ((Element)text).Bind(item.Item, text, static (text, message) =&gt; text.Content = message.Body);
///
///     return box;
/// }
/// </code>
/// </example>
public sealed class VirtualItem<TItem>
{
    /// <summary>Creates the item of a Component that shows the first item of a collection.</summary>
    /// <param name="item">The value.</param>
    /// <param name="index">The place of the value in the collection.</param>
    internal VirtualItem(Signal<TItem> item, Signal<int> index)
    {
        Item = item;
        Index = index;
    }

    /// <summary>Gets the Signal of the value of the item, which the framework writes when the Component is reused.</summary>
    public Signal<TItem> Item { get; }

    /// <summary>Gets the Signal of the place of the item in the collection, from <c>0</c>, which the framework writes when the item moves or the Component is reused.</summary>
    public Signal<int> Index { get; }
}
