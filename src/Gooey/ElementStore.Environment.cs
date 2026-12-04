namespace Gooey;

/// <content>The Environment column of the Element store.</content>
internal sealed partial class ElementStore
{
    /// <summary>
    /// The Environment of each Element, which Components mounted inside it read. A new Element takes that of its parent,
    /// so reading never walks up the tree.
    /// </summary>
    private EnvironmentValues[] _environment = new EnvironmentValues[InitialCapacity];

    /// <summary>Gets the Environment that Components mounted inside an Element read.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <returns>The Environment.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public EnvironmentValues Environment(ElementId id) => _environment[Index(id)];

    /// <summary>Changes the Environment of an Element, which Elements added inside it afterwards take over.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="environment">The Environment.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void SetEnvironment(ElementId id, EnvironmentValues environment) => _environment[Index(id)] = environment;
}
