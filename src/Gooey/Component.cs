namespace Gooey;

/// <summary>A function that builds the Elements of a Component from its props, and runs once each time the Component is mounted (ADR-0018).</summary>
/// <typeparam name="TProps">The type of the props.</typeparam>
/// <param name="setup">Adds the Elements of the Component and registers its cleanup.</param>
/// <param name="props">The values the caller gives the Component, which may include children it accepts.</param>
/// <returns>The one Element the Component added through <paramref name="setup"/>, with everything else inside it.</returns>
/// <remarks>
/// <para>
/// A static method is a Component, and so is a method of a record. A Component is mounted with
/// <see cref="Window.Mount"/>, with <c>Mount</c> on an Element, or from another Component with
/// <see cref="ComponentSetup.Mount"/>. It does not run again when state changes.
/// </para>
/// <para>
/// Removing the Element a Component returned, or an Element above it, unmounts the Component, and so does closing the
/// window. The Components of a subtree clean up children before parents, each exactly once.
/// </para>
/// <para>
/// A Component accepts children as a prop, such as an <see cref="Action{T}"/> of the <see cref="Element"/> to put them in.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// static Element Badge(ComponentSetup setup, string label)
/// {
///     var box = setup.AddBox(new Rect(8f, 8f, 80f, 24f), Color.White, cornerRadius: 12f);
///     box.AddText(new Point(8f, 2f), label, new Font("Segoe UI", 14f), Color.Black); // Placed from the Box.
///
///     return box;
/// }
///
/// var badge = window.Mount(Badge, "New");
/// badge.Remove();
/// </code>
/// </example>
public delegate Element Component<in TProps>(ComponentSetup setup, TProps props);
