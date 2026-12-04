namespace Gooey;

/// <summary>What it takes to mount a Component again after a Hot Reload update.</summary>
/// <param name="component">The Component.</param>
/// <param name="environment">The Environment the Component started with.</param>
internal abstract class MountRecord(Delegate component, EnvironmentValues environment)
{
    /// <summary>Gets the Component.</summary>
    public Delegate Component => component;

    /// <summary>Gets the Environment the Component started with.</summary>
    public EnvironmentValues Environment => environment;

    /// <summary>Gets or sets the Element the Component returned.</summary>
    public ElementId Element { get; set; }

    /// <summary>Gets or sets the record of the child Component that returned the same Element, if any.</summary>
    public MountRecord? Inner { get; set; }

    /// <summary>Gets or sets whether the Component threw when it was last mounted again, which leaves its Element empty.</summary>
    public bool IsFailed { get; set; }

    /// <summary>Gets whether this Component, or one that returned the same Element, passes a test.</summary>
    /// <param name="isAffected">The test.</param>
    /// <returns><see langword="true"/> when any of them passes.</returns>
    public bool IsAffected(Predicate<Delegate> isAffected) => isAffected(component) || Inner?.IsAffected(isAffected) == true;

    /// <summary>Mounts the Component with the same props.</summary>
    /// <param name="window">The window.</param>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <returns>The Element the Component built.</returns>
    public abstract Element Mount(Window window, ElementId parent);
}

/// <summary>The record of a Component with props of one type.</summary>
/// <typeparam name="TProps">The type of the props.</typeparam>
/// <param name="component">The Component.</param>
/// <param name="props">The props it was given.</param>
/// <param name="environment">The Environment the Component started with.</param>
internal sealed class MountRecord<TProps>(Component<TProps> component, TProps props, EnvironmentValues environment)
    : MountRecord(component, environment)
{
    /// <inheritdoc/>
    public override Element Mount(Window window, ElementId parent) => window.MountIn(parent, component, props, Environment);
}
